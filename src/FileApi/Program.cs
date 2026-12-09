using FileApi.Messaging;
using FileProcessing.Shared;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Cau hinh RabbitMQ
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<RabbitMqJobPublisher>();

// Cau hinh database SQLite dung chung voi ProcessingWorker
var databasePath = RepoPathResolver.Resolve(
    builder.Configuration["Database:Path"]
        ?? "src/FileApi/storage/fileprocessing.db");

Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

builder.Services.AddDbContext<FileProcessingDbContext>(options =>
    options.UseSqlite(new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        DefaultTimeout = 30
    }.ToString()));

var app = builder.Build();

// Tao database/bang neu chua co
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FileProcessingDbContext>();
    DatabaseInitializer.Initialize(db);
}

// Thư mục lưu tệp
var storagePath = Path.Combine(
    app.Environment.ContentRootPath,
    "storage"
);

Directory.CreateDirectory(storagePath);

// API kiểm tra hệ thống
app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        message = "He thong xu ly tep bat dong bo",
        status = "Running"
    });
});

// API kiểm tra sức khỏe
app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy"
    });
});

// API upload tệp
app.MapPost("/files", async (IFormFile file) =>
{
    // Kiểm tra file
    if (file == null || file.Length == 0)
    {
        return Results.BadRequest(new
        {
            message = "File khong duoc rong"
        });
    }

    // Tạo ID riêng cho file
    var fileId = Guid.NewGuid().ToString();

    // Lấy phần mở rộng của file
    var extension = Path.GetExtension(file.FileName);

    // Tạo tên file lưu trên máy
    var savedFileName = fileId + extension;

    // Đường dẫn lưu file
    var filePath = Path.Combine(
        storagePath,
        savedFileName
    );

    // Lưu file vào thư mục storage
    await using var stream = new FileStream(
        filePath,
        FileMode.Create
    );

    await file.CopyToAsync(stream);

    // Trả kết quả upload
    return Results.Created(
        $"/files/{fileId}",
        new
        {
            id = fileId,
            fileName = file.FileName,
            savedFileName = savedFileName,
            size = file.Length,
            message = "Upload thanh cong"
        }
    );
})
.DisableAntiforgery();

// API tao Job xu ly tep
app.MapPost("/jobs", async (
    CreateJobRequest request,
    FileProcessingDbContext db,
    RabbitMqJobPublisher publisher,
    CancellationToken cancellationToken) =>
{
    // Kiem tra fileId
    if (string.IsNullOrWhiteSpace(request.FileId))
    {
        return Results.BadRequest(new
        {
            message = "fileId khong duoc rong"
        });
    }

    // fileId phai la GUID hop le (tranh duong dan khong an toan)
    if (!Guid.TryParse(request.FileId, out _))
    {
        return Results.BadRequest(new
        {
            message = "fileId khong hop le"
        });
    }

    // Tim file trong thu muc storage
    // Ten file duoc luu luc upload la: fileId + phan mo rong
    var matchedFiles = Directory.GetFiles(
        storagePath,
        request.FileId + ".*"
    );

    if (matchedFiles.Length == 0)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay file voi fileId da cung cap",
            fileId = request.FileId
        });
    }

    var storedFileName = Path.GetFileName(matchedFiles[0]);

    // Tao Job moi
    var job = new FileJob
    {
        FileId = request.FileId,
        FileName = storedFileName,
        Status = "Pending",
        CreatedAt = DateTime.UtcNow
    };

    // Luu Job vao database truoc khi gui message
    db.Jobs.Add(job);
    await db.SaveChangesAsync(cancellationToken);

    // Gui Job vao RabbitMQ de Worker xu ly sau
    try
    {
        await publisher.PublishAsync(job, cancellationToken);
    }
    catch (Exception ex)
    {
        // Khong gui duoc message thi xoa Job vua luu de khong de Job treo Pending
        db.Jobs.Remove(job);

        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception dbException)
        {
            app.Logger.LogError(
                dbException,
                "Khong the xoa Job {JobId} sau khi gui RabbitMQ that bai",
                job.Id);
        }

        app.Logger.LogError(
            ex,
            "Khong the gui Job {JobId} vao RabbitMQ",
            job.Id);

        return Results.Json(
            new
            {
                message = "Khong the gui Job vao RabbitMQ"
            },
            statusCode: StatusCodes.Status503ServiceUnavailable
        );
    }

    return Results.Created(
        $"/jobs/{job.Id}",
        job
    );
});

app.Run();

record CreateJobRequest(string FileId);

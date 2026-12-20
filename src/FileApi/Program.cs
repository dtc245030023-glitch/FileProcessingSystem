using System.Globalization;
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

// API lay danh sach Job
app.MapGet("/jobs", async (
    FileProcessingDbContext db,
    CancellationToken cancellationToken) =>
{
    var jobs = await db.Jobs
        .AsNoTracking()
        .OrderByDescending(job => job.CreatedAt)
        .ToListAsync(cancellationToken);

    return Results.Ok(jobs);
});

// API lay chi tiet mot Job theo ID
app.MapGet("/jobs/{id}", async (
    string id,
    FileProcessingDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(id, out var jobId))
    {
        return Results.BadRequest(new
        {
            message = "jobId khong hop le"
        });
    }

    var job = await db.Jobs
        .AsNoTracking()
        .FirstOrDefaultAsync(job => job.Id == jobId, cancellationToken);

    if (job is null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay job",
            jobId
        });
    }

    // Job dang Pending/Processing: tra 202 kem Location de client theo doi tiep
    if (IsJobInProgress(job.Status))
    {
        return Results.Accepted($"/jobs/{job.Id}", job);
    }

    return Results.Ok(job);
});

// API lay ket qua xu ly file theo FileId (chon Job moi nhat neu co nhieu Job)
app.MapGet("/files/{id}/result", async (
    string id,
    FileProcessingDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(id, out var fileId))
    {
        return Results.BadRequest(new
        {
            message = "fileId khong hop le"
        });
    }

    var normalizedFileId = fileId.ToString();

    var job = await db.Jobs
        .AsNoTracking()
        .Where(job => job.FileId.ToLower() == normalizedFileId)
        .OrderByDescending(job => job.CreatedAt)
        .FirstOrDefaultAsync(cancellationToken);

    if (job is null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay ket qua xu ly cho file",
            fileId = normalizedFileId
        });
    }

    // Job dang Pending/Processing: ket qua chua san sang
    if (IsJobInProgress(job.Status))
    {
        return Results.Accepted($"/files/{normalizedFileId}/result", new
        {
            fileId = job.FileId,
            jobId = job.Id,
            status = job.Status,
            message = string.Equals(job.Status, "Pending", StringComparison.OrdinalIgnoreCase)
                ? "File dang cho xu ly"
                : "File dang duoc xu ly"
        });
    }

    // Job da that bai
    if (string.Equals(job.Status, "Failed", StringComparison.OrdinalIgnoreCase))
    {
        return Results.Ok(new
        {
            fileId = job.FileId,
            jobId = job.Id,
            status = job.Status,
            errorMessage = job.ErrorMessage,
            createdAt = job.CreatedAt,
            completedAt = job.CompletedAt
        });
    }

    // Job da hoan thanh: tach them sha256 va sizeBytes tu chuoi Result
    var (sha256, sizeBytes) = ParseProcessingResult(job.Result);

    return Results.Ok(new
    {
        fileId = job.FileId,
        jobId = job.Id,
        status = job.Status,
        result = job.Result,
        sha256,
        sizeBytes,
        createdAt = job.CreatedAt,
        completedAt = job.CompletedAt
    });
});

app.Run();

static bool IsJobInProgress(string? status) =>
    string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase)
    || string.Equals(status, "Processing", StringComparison.OrdinalIgnoreCase);

static (string? Sha256, long? SizeBytes) ParseProcessingResult(string? result)
{
    if (string.IsNullOrWhiteSpace(result))
    {
        return (null, null);
    }

    const string hashPrefix = "SHA-256=";
    const string sizePrefix = "SizeBytes=";

    string? sha256 = null;
    long? sizeBytes = null;

    foreach (var part in result.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (part.StartsWith(hashPrefix, StringComparison.Ordinal))
        {
            sha256 = part[hashPrefix.Length..];
        }
        else if (part.StartsWith(sizePrefix, StringComparison.Ordinal)
            && long.TryParse(
                part[sizePrefix.Length..],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var parsedSize))
        {
            sizeBytes = parsedSize;
        }
    }

    return (sha256, sizeBytes);
}

record CreateJobRequest(string FileId);

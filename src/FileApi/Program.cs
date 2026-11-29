
var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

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

app.Run();

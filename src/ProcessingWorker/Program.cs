using FileProcessing.Shared;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProcessingWorker;
using ProcessingWorker.Messaging;
using ProcessingWorker.Processing;

// Co dinh content root = thu muc chua appsettings.json cua Worker.
// Neu khong dat, khi chay DLL tu thu muc khac (vd. repo root) appsettings.json
// se khong duoc nap va cac gia tri nhu UserName se roi ve mac dinh.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.Configure<StorageOptions>(
    builder.Configuration.GetSection(StorageOptions.SectionName));

// Database SQLite dung chung voi FileApi
var databasePath = RepoPathResolver.Resolve(
    builder.Configuration["Database:Path"]
        ?? "src/FileApi/storage/fileprocessing.db");

Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

builder.Services.AddDbContextFactory<FileProcessingDbContext>(options =>
    options.UseSqlite(new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        DefaultTimeout = 30
    }.ToString()));

builder.Services.AddSingleton<JobProcessor>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Tao database/bang neu chua co
using (var scope = host.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider
        .GetRequiredService<IDbContextFactory<FileProcessingDbContext>>();

    await using var db = await dbFactory.CreateDbContextAsync();
    DatabaseInitializer.Initialize(db);
}

host.Run();

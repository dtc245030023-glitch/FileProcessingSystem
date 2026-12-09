using System.Security.Cryptography;
using System.Text.Json;
using FileProcessing.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ProcessingWorker.Processing;

/// <summary>
/// Xu ly mot Job: chuyen trang thai Processing -> Completed/Failed,
/// xu ly file, cap nhat database SQLite dung chung voi FileApi
/// va ghi them file JSON de tien debug.
/// </summary>
public sealed class JobProcessor
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly ILogger<JobProcessor> _logger;
    private readonly IDbContextFactory<FileProcessingDbContext> _dbFactory;
    private readonly string _storageRoot;
    private readonly string _resultsRoot;

    public JobProcessor(
        IOptions<StorageOptions> storageOptions,
        IDbContextFactory<FileProcessingDbContext> dbFactory,
        ILogger<JobProcessor> logger)
    {
        _logger = logger;
        _dbFactory = dbFactory;

        var storage = storageOptions.Value;
        _storageRoot = RepoPathResolver.Resolve(storage.RootPath);
        _resultsRoot = RepoPathResolver.Resolve(storage.ResultsPath);

        Directory.CreateDirectory(_resultsRoot);

        _logger.LogInformation("Storage root: {StorageRoot}", _storageRoot);
        _logger.LogInformation("Results root: {ResultsRoot}", _resultsRoot);
    }

    public async Task ProcessAsync(FileJob job, CancellationToken cancellationToken)
    {
        job.Status = "Processing";
        job.Result = null;
        job.ErrorMessage = null;
        job.CompletedAt = null;

        try
        {
            // 1. Ghi nhan trang thai Processing (database + file JSON)
            await PersistAsync(job, cancellationToken);

            _logger.LogInformation(
                "Job {JobId}: Processing - file {FileName} (fileId {FileId})",
                job.Id,
                job.FileName,
                job.FileId);

            var filePath = ResolveFilePath(job.FileName);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    $"Khong tim thay file '{job.FileName}' trong storage.",
                    filePath);
            }

            long size;
            string sha256;

            await using (var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true))
            {
                size = stream.Length;
                sha256 = Convert
                    .ToHexString(await SHA256.HashDataAsync(stream, cancellationToken))
                    .ToLowerInvariant();
            }

            // 2. Ghi nhan trang thai Completed
            job.Status = "Completed";
            job.Result = $"SHA-256={sha256};SizeBytes={size}";
            job.CompletedAt = DateTime.UtcNow;

            await PersistAsync(job, cancellationToken);

            _logger.LogInformation(
                "Job {JobId}: Completed - {SizeBytes} bytes, SHA-256 {Sha256}",
                job.Id,
                size,
                sha256);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Dang tat ung dung: khong danh dau Failed, de RabbitMQ tra message lai queue.
            throw;
        }
        catch (Exception ex)
        {
            // 3. Ghi nhan trang thai Failed
            job.Status = "Failed";
            job.ErrorMessage = ex.Message;
            job.CompletedAt = DateTime.UtcNow;

            try
            {
                await PersistAsync(job, CancellationToken.None);
            }
            catch (Exception persistException)
            {
                _logger.LogError(
                    persistException,
                    "Job {JobId}: khong ghi duoc trang thai Failed",
                    job.Id);
            }

            _logger.LogError(ex, "Job {JobId}: Failed", job.Id);

            // Nem lai de Worker quyet dinh thu lai / chuyen sang queue that bai.
            throw;
        }
    }

    private async Task PersistAsync(FileJob job, CancellationToken cancellationToken)
    {
        await SaveToDatabaseAsync(job, cancellationToken);
        await SaveStatusFileAsync(job, cancellationToken);
    }

    /// <summary>
    /// Cap nhat Job trong database. Neu FileApi chua kip luu (message cu),
    /// tu tao ban ghi moi de khong mat thong tin Job.
    /// </summary>
    private async Task SaveToDatabaseAsync(FileJob job, CancellationToken cancellationToken)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

        var existing = await db.Jobs.FindAsync(
            new object?[] { job.Id },
            cancellationToken);

        if (existing is null)
        {
            db.Jobs.Add(job);
        }
        else
        {
            existing.FileId = job.FileId;
            existing.FileName = job.FileName;
            existing.Status = job.Status;
            existing.Result = job.Result;
            existing.ErrorMessage = job.ErrorMessage;
            existing.CreatedAt = job.CreatedAt;
            existing.CompletedAt = job.CompletedAt;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private string ResolveFilePath(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)
            || fileName != Path.GetFileName(fileName)
            || fileName.Contains("..", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Ten file khong hop le: '{fileName}'");
        }

        var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, fileName));

        var rootWithSeparator =
            _storageRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Duong dan file nam ngoai thu muc storage: '{fileName}'");
        }

        return fullPath;
    }

    /// <summary>
    /// Ghi trang thai Job ra file JSON. Ghi file tam roi doi ten de tranh file bi ghi do dang.
    /// </summary>
    private async Task SaveStatusFileAsync(FileJob job, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_resultsRoot);

        var finalPath = Path.Combine(_resultsRoot, $"{job.Id}.json");
        var tempPath = finalPath + ".tmp";

        await using (var stream = new FileStream(
            tempPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 4096,
            useAsync: true))
        {
            await JsonSerializer.SerializeAsync(
                stream,
                job,
                JsonOptions,
                cancellationToken);
        }

        File.Move(tempPath, finalPath, overwrite: true);
    }
}

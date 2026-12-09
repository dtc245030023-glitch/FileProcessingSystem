namespace ProcessingWorker.Messaging;

/// <summary>
/// Cau hinh ket noi RabbitMQ va queue cho Worker.
/// Mat khau KHONG dat trong appsettings.json (tranh lo vao Git).
/// Dat bang: dotnet user-secrets set "RabbitMq:Password" "<mat-khau>" --project src/ProcessingWorker
/// Hoac bien moi truong: RabbitMq__Password
/// </summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = string.Empty;

    /// <summary>Queue chinh nhan Job tu FileApi.</summary>
    public string QueueName { get; set; } = "file-processing-queue";

    /// <summary>Queue luu Job that bai sau khi het so lan thu lai.</summary>
    public string FailedQueueName { get; set; } = "file-processing-queue.failed";

    /// <summary>So lan thu lai toi da truoc khi chuyen sang FailedQueueName.</summary>
    public int MaxRetries { get; set; } = 3;

    public ushort PrefetchCount { get; set; } = 1;
}

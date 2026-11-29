
namespace FileProcessing.Shared;

public class FileJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string FileId { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public string? Result { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }
}

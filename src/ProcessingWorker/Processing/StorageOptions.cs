namespace ProcessingWorker.Processing;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Thu muc chua file upload cua FileApi.
    /// Duong dan tuong doi se duoc tinh tu thu muc goc cua repo.
    /// </summary>
    public string RootPath { get; set; } = "src/FileApi/storage";

    /// <summary>
    /// Thu muc ghi trang thai/ket qua xu ly cua tung Job.
    /// Duong dan tuong doi se duoc tinh tu thu muc goc cua repo.
    /// </summary>
    public string ResultsPath { get; set; } = "src/FileApi/storage/results";
}

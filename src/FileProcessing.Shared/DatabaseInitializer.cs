using Microsoft.EntityFrameworkCore;

namespace FileProcessing.Shared;

public static class DatabaseInitializer
{
    /// <summary>
    /// Tao file SQLite va bang neu chua co, sau do bat WAL
    /// de FileApi va ProcessingWorker cung doc/ghi an toan hon.
    /// </summary>
    public static void Initialize(FileProcessingDbContext db)
    {
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
    }
}

using Microsoft.EntityFrameworkCore;

namespace FileProcessing.Shared;

/// <summary>
/// DbContext dung chung cho ca FileApi va ProcessingWorker.
/// Ca hai cung tro ve MOT file SQLite de doc/ghi chung trang thai Job.
/// </summary>
public sealed class FileProcessingDbContext : DbContext
{
    public FileProcessingDbContext(DbContextOptions<FileProcessingDbContext> options)
        : base(options)
    {
    }

    public DbSet<FileJob> Jobs => Set<FileJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var job = modelBuilder.Entity<FileJob>();

        job.ToTable("Jobs");
        job.HasKey(x => x.Id);

        job.Property(x => x.FileId)
            .IsRequired()
            .HasMaxLength(64);

        job.Property(x => x.FileName)
            .IsRequired()
            .HasMaxLength(260);

        job.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(32);

        job.Property(x => x.Result)
            .HasMaxLength(4000);

        job.Property(x => x.ErrorMessage)
            .HasMaxLength(4000);

        job.HasIndex(x => x.FileId);
        job.HasIndex(x => x.Status);
    }
}

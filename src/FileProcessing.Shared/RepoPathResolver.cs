namespace FileProcessing.Shared;

/// <summary>
/// Chuyen duong dan tuong doi trong cau hinh thanh duong dan tuyet doi,
/// dua tren thu muc goc cua repo (tim thay bang FileProcessingSystem.slnx).
/// Giup FileApi va ProcessingWorker tro ve CUNG mot file SQLite
/// du chay tu thu muc lam viec khac nhau.
/// </summary>
public static class RepoPathResolver
{
    private const string SolutionFileName = "FileProcessingSystem.slnx";

    public static string Resolve(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("Duong dan cau hinh khong duoc rong.", nameof(relativePath));
        }

        if (Path.IsPathRooted(relativePath))
        {
            return Path.GetFullPath(relativePath);
        }

        var repoRoot = FindRepoRoot() ?? Directory.GetCurrentDirectory();

        return Path.GetFullPath(Path.Combine(repoRoot, relativePath));
    }

    private static string? FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}

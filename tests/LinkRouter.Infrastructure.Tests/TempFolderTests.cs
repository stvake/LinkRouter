namespace LinkRouter.Infrastructure.Tests;

/// <summary>
/// Base for tests that use real files: each test gets its own empty folder,
/// deleted afterwards (xUnit creates the class anew for every test and then
/// disposes it).
/// </summary>
public abstract class TempFolderTests : IDisposable
{
    protected string Folder { get; } = Directory.CreateTempSubdirectory("LinkRouter.Tests-").FullName;

    public void Dispose() => Directory.Delete(Folder, recursive: true);

    /// <summary>
    /// Keeps a file open so that nothing else can read or write it, like
    /// another program using it, until the result is disposed.
    /// </summary>
    protected static IDisposable Lock(string filePath) =>
        new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
}

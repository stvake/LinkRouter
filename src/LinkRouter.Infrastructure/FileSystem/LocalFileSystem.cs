using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Infrastructure.FileSystem;

/// <summary>Adapter for <see cref="IFileSystem"/>: the real file system, the same on both OSes.</summary>
public sealed class LocalFileSystem : IFileSystem
{
    public bool FileExists(string path) => File.Exists(path);
}

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// The one file-system question Core needs: does a file exist?
/// </summary>
public interface IFileSystem
{
    bool FileExists(string path);
}

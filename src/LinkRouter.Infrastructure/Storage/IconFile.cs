namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Where a browser's icon is stored in the data folder (ADR-0014): one PNG per
/// browser id. Shared by the icon extractors of both OSes.
/// </summary>
internal static class IconFile
{
    /// <returns>The path relative to the data folder, as stored in <c>browsers.json</c>: <c>icons/&lt;id&gt;.png</c>.</returns>
    public static string RelativePath(string browserId) => $"icons/{browserId}.png";

    /// <summary>The full path of a browser's icon file; creates the <c>icons</c> folder if it is missing.</summary>
    public static string PrepareFullPath(string dataDirectory, string browserId)
    {
        var fullPath = Path.Combine(dataDirectory, RelativePath(browserId));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        return fullPath;
    }
}

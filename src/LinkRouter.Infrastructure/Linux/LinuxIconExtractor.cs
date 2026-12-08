using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Adapter for <see cref="IIconExtractor"/> on Linux (ADR-0023). Executables
/// carry no icon on Linux: the browser's desktop entry names one with
/// <c>Icon=</c>, found as a PNG in the icon theme (<see cref="IconTheme"/>) and
/// copied to <c>icons/&lt;id&gt;.png</c> in the data folder.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxIconExtractor : IIconExtractor
{
    private readonly string _dataDirectory;

    public LinuxIconExtractor(string dataDirectory)
    {
        _dataDirectory = dataDirectory;
    }

    public string? ExtractIcon(Browser browser)
    {
        var relativePath = $"icons/{browser.Id}.png";
        try
        {
            // Any entry that runs this program, not only browsers': a browser
            // added by hand may have an entry in another category.
            var entry = DesktopEntry.ReadAll().FirstOrDefault(e =>
                !e.Hidden && e.Icon is not null && RunsProgram(e, browser.ExecutablePath));
            var png = entry is null ? null : IconTheme.FindPng(entry.Icon!);
            if (png is null)
                return null;

            var fullPath = Path.Combine(_dataDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.Copy(png, fullPath, overwrite: true);
            return relativePath;
        }
        catch (Exception)
        {
            // Any failure just means "no icon": the popup shows the name instead.
            return null;
        }
    }

    /// <summary>
    /// The entry runs this program: the same path, or both lead to the same
    /// file through links (e.g. the entry's /usr/bin/google-chrome-stable and
    /// a browser added by hand as /opt/google/chrome/google-chrome, where that
    /// link leads).
    /// </summary>
    private static bool RunsProgram(DesktopEntry entry, string executablePath)
    {
        var program = DesktopEntryCommand.UrlProgram(entry);
        return program is not null
               && (program == executablePath || RealPath(program) == RealPath(executablePath));
    }

    /// <summary>The file a path finally leads to, following links; the path itself if it isn't a link.</summary>
    private static string RealPath(string path)
    {
        try
        {
            return File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName ?? path;
        }
        catch (IOException)
        {
            return path; // e.g. the file doesn't exist
        }
    }
}

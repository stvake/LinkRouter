using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Adapter for <see cref="IBrowserAutoDetector"/> on Linux: finds
/// browsers through their desktop entries (<see cref="DesktopEntry"/>), however
/// they were installed. A browser is an entry that:
/// <list type="number">
///   <item>is in the WebBrowser category, isn't hidden, and its TryExec program (if any) exists;</item>
///   <item>runs one program with the URL and nothing else (<see cref="DesktopEntryCommand"/>);
///         Flatpak apps run through their exported script;</item>
///   <item>isn't a helper that opens "the default browser" (once Link Router is
///         the default, that would open Link Router again), nor Link Router itself.</item>
/// </list>
/// Each program is reported once (of two entries for one program, the first).
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxBrowserAutoDetector : IBrowserAutoDetector
{
    // Programs that open whatever the default browser is.
    private static readonly HashSet<string> DefaultBrowserOpeners = new()
    {
        "xdg-open", "exo-open", "gio", "sensible-browser", "x-www-browser", "gnome-www-browser", "www-browser",
    };

    private readonly string? _ownExecutablePath;

    /// <param name="ownExecutablePath">Link Router's own executable, never reported as a browser; null if unknown.</param>
    public LinuxBrowserAutoDetector(string? ownExecutablePath)
    {
        _ownExecutablePath = ownExecutablePath;
    }

    /// <returns>Sorted by name, so the order doesn't depend on where each entry was found.</returns>
    public IReadOnlyList<DetectedBrowser> DetectInstalledBrowsers() =>
        FindBrowsers().OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>The name of the browser whose entry runs exactly this program (Linux paths are case-sensitive).</summary>
    public string? KnownName(string executablePath) =>
        FindBrowsers().FirstOrDefault(b => b.ExecutablePath == executablePath)?.Name;

    private List<DetectedBrowser> FindBrowsers()
    {
        var browsers = new List<DetectedBrowser>();

        foreach (var entry in DesktopEntry.ReadAll())
        {
            if (entry.Hidden || entry.Name is null || !entry.Categories.Contains("WebBrowser"))
                continue;
            if (entry.TryExec is not null && DesktopEntryCommand.FindProgram(entry.TryExec) is null)
                continue; // the application isn't installed any more

            var program = DesktopEntryCommand.UrlProgram(entry);
            if (program is null
                || DefaultBrowserOpeners.Contains(Path.GetFileName(program))
                || program == _ownExecutablePath
                || browsers.Any(b => b.ExecutablePath == program))
                continue;

            browsers.Add(new DetectedBrowser(entry.Name, program));
        }

        return browsers;
    }
}

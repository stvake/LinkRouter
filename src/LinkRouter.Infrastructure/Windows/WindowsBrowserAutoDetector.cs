using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Infrastructure.Windows;

/// <summary>
/// Adapter for <see cref="IBrowserAutoDetector"/> on Windows: looks for
/// well-known browsers in the Program Files folders and returns the ones whose
/// executable exists.
///
/// TODO:
/// also read the StartMenuInternet registry keys (HKLM and HKCU), which
/// finds browsers installed elsewhere, e.g. per-user installs under %LOCALAPPDATA%.
/// 
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsBrowserAutoDetector : IBrowserAutoDetector
{
    // (id, display name, path relative to a Program Files folder)
    private static readonly (string Id, string Name, string RelativePath)[] KnownBrowsers =
    {
        ("chrome",  "Google Chrome",   @"Google\Chrome\Application\chrome.exe"),
        ("edge",    "Microsoft Edge",  @"Microsoft\Edge\Application\msedge.exe"),
        ("firefox", "Mozilla Firefox", @"Mozilla Firefox\firefox.exe"),
        ("brave",   "Brave",           @"BraveSoftware\Brave-Browser\Application\brave.exe"),
        ("vivaldi", "Vivaldi",         @"Vivaldi\Application\vivaldi.exe"),
        ("opera",   "Opera",           @"Opera\launcher.exe"),
    };

    public IReadOnlyList<Browser> DetectInstalledBrowsers()
    {
        // Keyed by executable path (case-insensitive, as Windows paths are),
        // so the same executable is never listed twice.
        var found = new Dictionary<string, Browser>(StringComparer.OrdinalIgnoreCase);

        foreach (var (id, name, relativePath) in KnownBrowsers)
        {
            foreach (var root in GetProgramFilesRoots())
            {
                var fullPath = Path.Combine(root, relativePath);
                if (File.Exists(fullPath))
                    found[fullPath] = new Browser(id, name, fullPath, IconPath: null);
            }
        }

        return found.Values.ToArray();
    }

    /// <summary>"C:\Program Files" and, on 64-bit Windows, "C:\Program Files (x86)".</summary>
    private static IEnumerable<string> GetProgramFilesRoots()
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        if (!string.IsNullOrEmpty(programFiles))
            yield return programFiles;

        if (!string.IsNullOrEmpty(programFilesX86)
            && !string.Equals(programFilesX86, programFiles, StringComparison.OrdinalIgnoreCase))
            yield return programFilesX86;
    }
}

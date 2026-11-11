using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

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
    // (display name, path relative to a Program Files folder). Ids are given
    // when a browser is added (BrowserIdentity): msedge.exe → "msedge";
    // Opera's entry point is launcher.exe, so its id is "launcher".
    private static readonly (string Name, string RelativePath)[] KnownBrowsers =
    {
        ("Google Chrome",   @"Google\Chrome\Application\chrome.exe"),
        ("Microsoft Edge",  @"Microsoft\Edge\Application\msedge.exe"),
        ("Mozilla Firefox", @"Mozilla Firefox\firefox.exe"),
        ("Brave",           @"BraveSoftware\Brave-Browser\Application\brave.exe"),
        ("Vivaldi",         @"Vivaldi\Application\vivaldi.exe"),
        ("Opera",           @"Opera\launcher.exe"),
    };

    public IReadOnlyList<DetectedBrowser> DetectInstalledBrowsers()
    {
        var found = new List<DetectedBrowser>();

        foreach (var (name, relativePath) in KnownBrowsers)
        {
            // Each known browser at most once (the port's contract): if it is in
            // both Program Files folders, the first one found (64-bit) is used.
            var fullPath = GetProgramFilesRoots()
                .Select(root => Path.Combine(root, relativePath))
                .FirstOrDefault(File.Exists);

            if (fullPath is not null)
                found.Add(new DetectedBrowser(name, fullPath));
        }

        return found;
    }

    /// <summary>
    /// A known browser is recognised by the end of its path (e.g.
    /// <c>Google\Chrome\Application\chrome.exe</c>), so it is found wherever
    /// that folder lives, e.g. a per-user install under %LOCALAPPDATA%. Only the
    /// file name wouldn't do: Chromium is also chrome.exe.
    /// </summary>
    public string? KnownName(string executablePath)
    {
        foreach (var (name, relativePath) in KnownBrowsers)
        {
            if (executablePath.EndsWith(Path.DirectorySeparatorChar + relativePath, StringComparison.OrdinalIgnoreCase))
                return name;
        }
        return null;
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

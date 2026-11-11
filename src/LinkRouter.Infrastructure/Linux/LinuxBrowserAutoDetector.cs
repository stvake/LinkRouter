using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Adapter for <see cref="IBrowserAutoDetector"/> on Linux.
///
/// TODO:
/// find installed browsers by reading the .desktop files in
/// /usr/share/applications and ~/.local/share/applications whose MimeType
/// includes x-scheme-handler/http (and/or by looking for common browser
/// binaries such as firefox, google-chrome, chromium on $PATH).
/// 
/// </summary>
public sealed class LinuxBrowserAutoDetector : IBrowserAutoDetector
{
    public IReadOnlyList<DetectedBrowser> DetectInstalledBrowsers()
    {
        return Array.Empty<DetectedBrowser>();
    }

    public string? KnownName(string executablePath)
    {
        return null;
    }
}

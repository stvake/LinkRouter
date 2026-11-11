using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Finds browsers already installed on this machine. Implemented per OS,
/// since install locations differ between Windows and Linux.
/// </summary>
public interface IBrowserAutoDetector
{
    /// <returns>
    /// The browsers found, each browser at most once (if it is installed in
    /// several places, one of them). Two results with the same executable name
    /// are therefore two different browsers. An empty list is a valid result,
    /// not an error.
    /// </returns>
    IReadOnlyList<DetectedBrowser> DetectInstalledBrowsers();

    /// <summary>
    /// The display name of a well-known browser (e.g. "Google Chrome") if this
    /// executable is one, so a browser added by hand gets a proper name
    /// pre-filled. Uses the same knowledge as detection.
    /// </summary>
    /// <returns>Null if the executable isn't a known browser.</returns>
    string? KnownName(string executablePath);
}

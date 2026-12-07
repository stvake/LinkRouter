using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Gets a browser's icon from the system (the executable on Windows, the
/// desktop entry on Linux) and stores it as a PNG in the app's data folder.
/// Implemented per OS. Called when a browser is added, and again when its
/// program is updated (re-detection, Add, Edit), never on a click.
/// </summary>
public interface IIconExtractor
{
    /// <returns>
    /// The stored icon's path, relative to the data folder (e.g.
    /// <c>icons/chrome.png</c>); or null if the browser has no icon or it
    /// couldn't be extracted. That is an expected outcome (the popup then shows
    /// the browser's name), so it is reported through the return value, not an
    /// exception.
    /// </returns>
    string? ExtractIcon(Browser browser);
}

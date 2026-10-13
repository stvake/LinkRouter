using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Application.UseCases;

/// <summary>
/// Command (CQS): adds browsers to the configured list. The single entry point
/// for adding browsers, so every way of adding one (auto-detection now, the
/// user later) gets its icon the same way. The icon is extracted here, once,
/// so a click never pays for it.
/// </summary>
public sealed class AddBrowsersCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IBrowserAutoDetector _autoDetector;
    private readonly IIconExtractor _iconExtractor;

    public AddBrowsersCommand(
        IBrowserRepository browsers,
        IBrowserAutoDetector autoDetector,
        IIconExtractor iconExtractor)
    {
        _browsers = browsers;
        _autoDetector = autoDetector;
        _iconExtractor = iconExtractor;
    }

    /// <summary>Adds every browser that auto-detection finds on this machine.</summary>
    public void AddDetected()
    {
        foreach (var browser in _autoDetector.DetectInstalledBrowsers())
            Add(browser);
    }

    private void Add(Browser browser)
    {
        // The detector only answers "which browsers exist"; the icon is filled
        // in here. Records are immutable, so "with" makes a copy with IconPath set.
        var iconPath = _iconExtractor.ExtractIcon(browser);
        _browsers.Add(browser with { IconPath = iconPath });
    }
}

using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Application.UseCases;

/// <summary>
/// Command (CQS): adds browsers to the configured list. The single entry point
/// for adding browsers, so every way of adding one (auto-detection now, the
/// user later) gets its icon the same way. The icon is extracted here, once,
/// so a click never pays for it.
/// It also keeps browser ids unique: the history and the popup refer to
/// browsers by id, so two browsers with one id would be indistinguishable.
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

    /// <summary>
    /// Adds every browser that auto-detection finds on this machine, except
    /// those whose id is already taken: by a configured browser (which is kept
    /// as it is), or by a browser detected earlier in the same run (e.g. the
    /// same browser installed in both Program Files folders; the first found wins).
    /// </summary>
    public void AddDetected()
    {
        var takenIds = _browsers.GetAll().Select(b => b.Id).ToHashSet();

        foreach (var browser in _autoDetector.DetectInstalledBrowsers())
        {
            // HashSet.Add returns false if the id was already in the set.
            // Checked before Add, so a skipped browser's icon isn't extracted either.
            if (takenIds.Add(browser.Id))
                Add(browser);
        }
    }

    private void Add(Browser browser)
    {
        // The detector only answers "which browsers exist"; the icon is filled
        // in here. Records are immutable, so "with" makes a copy with IconPath set.
        var iconPath = _iconExtractor.ExtractIcon(browser);
        _browsers.Add(browser with { IconPath = iconPath });
    }
}

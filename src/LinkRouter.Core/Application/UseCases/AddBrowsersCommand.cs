using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Application.UseCases;

/// <summary>
/// Command (CQS): adds browsers to the configured list. The single entry point
/// for adding browsers, so every way of adding one (auto-detection now, the
/// user later) gets its icon and its id the same way. The icon is extracted
/// here, once, so a click never pays for it.
/// A browser that is already configured is updated instead of added a second
/// time; which one that is, and the id of a new one, follow
/// <see cref="BrowserIdentity"/> (ADR-0017).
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
    /// Adds every browser that auto-detection finds on this machine. For each
    /// one found:
    /// <list type="bullet">
    ///   <item>a configured browser with the same path is updated (fresh icon);</item>
    ///   <item>otherwise, a configured browser with the same executable name is
    ///   updated (it has moved: new path, fresh icon). If there are several, the
    ///   one with the same name is updated; if that doesn't single one out, none
    ///   is touched, rather than updating the wrong one;</item>
    ///   <item>otherwise it is added with a new id.</item>
    /// </list>
    /// Updated browsers keep their id, name and place in the list.
    /// </summary>
    public void AddDetected()
    {
        // The configured browsers, plus those added in this run, so that new
        // ids are checked against all of them.
        var current = _browsers.GetAll().ToList();

        // Browsers added or updated in this run aren't matched again. The
        // detector reports each browser once, so a second executable with the
        // same name in one run (Chrome and Chromium are both chrome.exe) is a
        // different browser and must get its own entry.
        var handledIds = new HashSet<string>();

        foreach (var detected in _autoDetector.DetectInstalledBrowsers())
        {
            var matches = BrowserIdentity.FindMatches(
                current.Where(b => !handledIds.Contains(b.Id)), detected.ExecutablePath);

            var existing = matches.SamePath ?? PickByName(matches.SameExecutableName, detected.Name);

            if (existing is not null)
            {
                var updated = Update(existing with { ExecutablePath = detected.ExecutablePath });
                current[current.FindIndex(b => b.Id == updated.Id)] = updated;
                handledIds.Add(updated.Id);
            }
            else if (matches.SameExecutableName.Count == 0)
            {
                var id = BrowserIdentity.NewId(detected.ExecutablePath, current.Select(b => b.Id));
                var added = Add(new Browser(id, detected.Name, detected.ExecutablePath, IconPath: null));
                current.Add(added);
                handledIds.Add(added.Id);
            }
            // else: several browsers with this executable name and none clearly
            // this one; all of them are left as they are.
        }
    }

    /// <summary>
    /// Which of the browsers with the same executable name to update: the only
    /// one, or the only one with the same name; otherwise none.
    /// </summary>
    private static Browser? PickByName(IReadOnlyList<Browser> sameExecutableName, string detectedName)
    {
        if (sameExecutableName.Count == 1)
            return sameExecutableName[0];

        var sameName = sameExecutableName
            .Where(b => string.Equals(b.Name, detectedName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return sameName.Count == 1 ? sameName[0] : null;
    }

    private Browser Add(Browser browser)
    {
        // Records are immutable, so "with" makes a copy with IconPath set.
        var withIcon = browser with { IconPath = _iconExtractor.ExtractIcon(browser) };
        _browsers.Add(withIcon);
        return withIcon;
    }

    private Browser Update(Browser browser)
    {
        // The icon is extracted again too: the path may point to a newer
        // version of the browser, whose icon may have changed.
        var withIcon = browser with { IconPath = _iconExtractor.ExtractIcon(browser) };
        _browsers.Replace(withIcon);
        return withIcon;
    }
}

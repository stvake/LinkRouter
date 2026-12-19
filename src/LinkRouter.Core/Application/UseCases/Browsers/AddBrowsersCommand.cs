using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): adds browsers to the configured list. The single entry point
/// for adding browsers, so every way of adding one (auto-detection, or the
/// user picking an executable) gets its icon and its id the same way. The icon is extracted
/// here, once, so a click never pays for it.
/// A browser that is already configured is updated instead of added a second
/// time; which one that is, and the id of a new one, follow
/// <see cref="BrowserIdentity"/> (ADR-0017). A new id is never one the history
/// still holds, so a new browser never takes over a removed one's choices
/// (ADR-0027).
/// </summary>
public sealed class AddBrowsersCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IHistoryStore _history;
    private readonly IBrowserAutoDetector _autoDetector;
    private readonly IIconExtractor _iconExtractor;
    private readonly IFileSystem _fileSystem;

    public AddBrowsersCommand(
        IBrowserRepository browsers,
        IHistoryStore history,
        IBrowserAutoDetector autoDetector,
        IIconExtractor iconExtractor,
        IFileSystem fileSystem)
    {
        _browsers = browsers;
        _history = history;
        _autoDetector = autoDetector;
        _iconExtractor = iconExtractor;
        _fileSystem = fileSystem;
    }

    /// <summary>
    /// Adds every browser that auto-detection finds on this machine. For each
    /// one found:
    /// <list type="bullet">
    ///   <item>a configured browser with the same path is updated (fresh icon);</item>
    ///   <item>otherwise, a configured browser with the same executable name
    ///   whose executable no longer exists is updated: it has moved (new path,
    ///   fresh icon). If there are several, the one with the same name is
    ///   updated; if that doesn't single one out, none is touched, rather than
    ///   updating the wrong one;</item>
    ///   <item>otherwise it is added with a new id. That includes a browser
    ///   with the same executable name as a configured one whose executable
    ///   still exists: that is a different browser (Tor Browser and Firefox
    ///   are both firefox.exe), ADR-0018. If its name is taken, it gets a
    ///   number (<see cref="BrowserName.Unique"/>), so that rules naming the
    ///   configured browser keep working.</item>
    /// </list>
    /// Updated browsers keep their id, name and place in the list.
    /// </summary>
    public void AddDetected()
    {
        // The configured browsers, plus those added in this run, so that new
        // ids are checked against all of them.
        var current = _browsers.GetAll().ToList();
        var historyIds = HistoryIds();

        // Browsers added or updated in this run aren't matched again. The
        // detector reports each browser once, so a second executable with the
        // same name in one run (Chrome and Chromium are both chrome.exe) is a
        // different browser and must get its own entry.
        var handledIds = new HashSet<string>();

        foreach (var detected in _autoDetector.DetectInstalledBrowsers())
        {
            var matches = BrowserIdentity.FindMatches(
                current.Where(b => !handledIds.Contains(b.Id)), detected.ExecutablePath);

            // Same executable name only means "the same browser, moved" if that
            // browser's executable is gone. If it is still there, it's another
            // browser that happens to use the same file name.
            var moved = matches.SameExecutableName
                .Where(b => !_fileSystem.FileExists(b.ExecutablePath))
                .ToList();

            var existing = matches.SamePath ?? PickByName(moved, detected.Name);

            if (existing is not null)
            {
                var updated = Update(existing with { ExecutablePath = detected.ExecutablePath });
                handledIds.Add(updated.Id);
            }
            else if (moved.Count == 0)
            {
                var id = BrowserIdentity.NewId(detected.ExecutablePath, current.Select(b => b.Id), historyIds);
                var name = BrowserName.Unique(detected.Name, current.Select(b => b.Name).ToList());
                var added = Add(new Browser(id, name, detected.ExecutablePath, IconPath: null));
                current.Add(added);
                handledIds.Add(added.Id);
            }
            // else: several moved browsers with this executable name and none
            // clearly this one; all of them are left as they are.
        }
    }

    /// <summary>
    /// Adds an executable the user picked, under the name they confirmed
    /// (after <see cref="PreviewManualAddQuery"/>). The same executable is never
    /// configured twice: if a configured browser already has this path, that
    /// browser is updated, whatever <paramref name="browserIdToUpdate"/> says.
    /// Otherwise, if they chose to update one of the matches,
    /// <paramref name="browserIdToUpdate"/> names it. An updated browser gets the
    /// new path and a fresh icon, keeping its id, name and place in the list
    /// (renaming is done with <see cref="EditBrowserCommand"/>).
    /// Otherwise (null, or an id that is no longer configured) it is added as a
    /// new browser with a new id, under <paramref name="name"/>.
    /// </summary>
    /// <param name="executablePath">Full path of the executable the user picked.</param>
    /// <param name="name">The name for a new browser (see <see cref="BrowserName.Clean"/>); not used for an update.</param>
    /// <param name="browserIdToUpdate">Id of the configured browser to update, one of the matches from
    /// <see cref="PreviewManualAddQuery"/>; null to add a new browser (unless the path is already configured).</param>
    public void AddManually(string executablePath, string name, string? browserIdToUpdate)
    {
        var configured = _browsers.GetAll();

        // The same path always wins, so the dialog can't create a duplicate.
        var existing = BrowserIdentity.FindMatches(configured, executablePath).SamePath
                       ?? (browserIdToUpdate is null ? null : configured.FirstOrDefault(b => b.Id == browserIdToUpdate));

        if (existing is not null)
        {
            Update(existing with { ExecutablePath = executablePath });
        }
        else
        {
            var id = BrowserIdentity.NewId(executablePath, configured.Select(b => b.Id), HistoryIds());
            Add(new Browser(id, BrowserName.Clean(name, executablePath), executablePath, IconPath: null));
        }
    }

    /// <summary>
    /// Which of the moved browsers with the same executable name to update:
    /// the only one, or the only one with the same name; otherwise none.
    /// </summary>
    private static Browser? PickByName(IReadOnlyList<Browser> moved, string detectedName)
    {
        if (moved.Count == 1)
            return moved[0];

        var sameName = moved
            .Where(b => string.Equals(b.Name, detectedName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return sameName.Count == 1 ? sameName[0] : null;
    }

    /// <summary>
    /// The ids the history still holds, for <see cref="BrowserIdentity.NewId"/>.
    /// Removed browsers' ids stay among them until their choices are trimmed
    /// away (ADR-0026) or the history is cleared (ADR-0027).
    /// </summary>
    private HashSet<string> HistoryIds() =>
        _history.LoadHistory().Select(e => e.BrowserId).ToHashSet();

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

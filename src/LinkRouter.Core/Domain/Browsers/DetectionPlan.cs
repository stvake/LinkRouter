namespace LinkRouter.Core.Domain.Browsers;

/// <summary>One change that detection makes to the configured browsers (<see cref="DetectionPlan"/>).</summary>
/// <param name="Browser">The browser as it should be saved, except for its icon, which is taken when it is saved.</param>
/// <param name="IsNew">True to add it; false to update the configured browser with the same id.</param>
public sealed record DetectionChange(Browser Browser, bool IsNew);

/// <summary>
/// Decides what detecting browsers changes in the configured list (ADR-0017,
/// ADR-0018, ADR-0034). Pure: what is installed and which programs are gone
/// is found out by the caller, and the changes are saved by the caller.
/// </summary>
public static class DetectionPlan
{
    /// <summary>
    /// For each browser found:
    /// <list type="bullet">
    ///   <item>a configured browser with the same path is updated (it gets a fresh icon);</item>
    ///   <item>otherwise, a configured browser with the same executable name
    ///   whose executable no longer exists is updated: it has moved (new path,
    ///   fresh icon). If there are several, the one with the same name is
    ///   updated; if that doesn't single one out, none is touched, rather than
    ///   updating the wrong one;</item>
    ///   <item>otherwise it is added with a new id. That includes a browser
    ///   with the same executable name as a configured one whose executable
    ///   still exists: that is a different browser (Tor Browser and Firefox
    ///   are both firefox.exe). If its name is taken, it gets a number
    ///   (<see cref="BrowserName.Unique"/>), so that rules naming the
    ///   configured browser keep working.</item>
    /// </list>
    /// Updated browsers keep their id and name.
    /// </summary>
    /// <param name="configured">The configured browsers.</param>
    /// <param name="detected">The browsers found, each at most once.</param>
    /// <param name="goneIds">The ids of the configured browsers whose executable no longer exists.</param>
    /// <param name="historyIds">The browser ids the history still holds: not given to a new browser (ADR-0027).</param>
    /// <returns>The changes, in the order the browsers were found.</returns>
    public static IReadOnlyList<DetectionChange> Decide(
        IReadOnlyList<Browser> configured,
        IReadOnlyList<DetectedBrowser> detected,
        IReadOnlySet<string> goneIds,
        IReadOnlyCollection<string> historyIds)
    {
        var changes = new List<DetectionChange>();

        // The configured browsers, plus those added in this run, so that new
        // ids and names are checked against all of them.
        var current = configured.ToList();

        // Browsers added or updated in this run aren't matched again. Each
        // browser is found once, so a second executable with the same name in
        // one run (Chrome and Chromium are both chrome.exe) is a different
        // browser and must get its own entry.
        var handledIds = new HashSet<string>();

        foreach (var found in detected)
        {
            var matches = BrowserIdentity.FindMatches(
                current.Where(b => !handledIds.Contains(b.Id)), found.ExecutablePath);

            // Same executable name only means "the same browser, moved" if that
            // browser's executable is gone. If it is still there, it's another
            // browser that happens to use the same file name.
            var moved = matches.SameExecutableName.Where(b => goneIds.Contains(b.Id)).ToList();
            var existing = matches.SamePath ?? PickMoved(moved, found.Name);

            if (existing is not null)
            {
                changes.Add(new DetectionChange(existing with { ExecutablePath = found.ExecutablePath }, IsNew: false));
                handledIds.Add(existing.Id);
            }
            else if (moved.Count == 0)
            {
                var added = NewBrowser(found, current, historyIds);
                changes.Add(new DetectionChange(added, IsNew: true));
                current.Add(added);
                handledIds.Add(added.Id);
            }
            // else: several moved browsers with this executable name and none
            // clearly this one; all of them are left as they are.
        }

        return changes;
    }

    /// <summary>
    /// Which of the moved browsers with the same executable name to update:
    /// the only one, or the only one with the same name; otherwise none.
    /// </summary>
    private static Browser? PickMoved(IReadOnlyList<Browser> moved, string detectedName)
    {
        if (moved.Count == 1)
            return moved[0];

        var sameName = moved.Where(b => BrowserName.AreSame(b.Name, detectedName)).ToList();
        return sameName.Count == 1 ? sameName[0] : null;
    }

    private static Browser NewBrowser(
        DetectedBrowser found, IReadOnlyList<Browser> current, IReadOnlyCollection<string> historyIds)
    {
        var id = BrowserIdentity.NewId(found.ExecutablePath, current.Select(b => b.Id), historyIds);
        var name = BrowserName.Unique(found.Name, current.Select(b => b.Name).ToList());
        return new Browser(id, name, found.ExecutablePath, IconPath: null);
    }
}

namespace LinkRouter.Core.Domain.Suggestion;

/// <summary>
/// The learned preference (ADR-0008, ADR-0016): which browser the history
/// suggests for a domain. Consulted only when no rule decides (ADR-0021,
/// <c>SuggestBrowserQuery</c>). Pure: the same inputs always give the same
/// output, with no I/O and no hidden state. Loading the inputs is the caller's job.
/// </summary>
public static class LearnedPreference
{
    /// <summary>How many of the most recent choices for a domain are looked at.</summary>
    public const int RecentChoicesConsidered = 5;

    /// <summary>
    /// Picks which configured browser (if any) should be pre-selected for a
    /// domain: the one with a strict majority of the domain's most recent
    /// choices. If the recent choices are split, there is no suggestion.
    /// </summary>
    /// <param name="domain">Domain of the clicked link, already normalized (lowercase, no "www.").</param>
    /// <param name="history">The history log (ADR-0009, trimmed by <see cref="HistoryTrim"/>), in any order.</param>
    /// <param name="excludedDomains">Domains the user never wants pre-selected.</param>
    /// <param name="knownBrowserIds">Ids of the browsers still configured; history for removed browsers is ignored.</param>
    /// <returns>The id of the browser to pre-select, or null if none should be.</returns>
    public static string? SuggestBrowserId(
        string domain,
        IReadOnlyList<LinkOpenedEvent> history,
        IReadOnlySet<string> excludedDomains,
        IReadOnlySet<string> knownBrowserIds)
    {
        if (excludedDomains.Contains(domain))
            return null;

        // The latest choices for this domain. Removed browsers are filtered out first.
        var recent = history
            .Where(e => e.Domain == domain && knownBrowserIds.Contains(e.BrowserId))
            .OrderByDescending(e => e.OpenedAtUtc)
            .Take(RecentChoicesConsidered)
            .ToList();

        if (recent.Count == 0)
            return null;

        var mostChosen = recent
            .GroupBy(e => e.BrowserId)
            .Select(g => new { BrowserId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .First();

        // Strict majority: more than half of the choices looked at.
        return mostChosen.Count * 2 > recent.Count ? mostChosen.BrowserId : null;
    }
}

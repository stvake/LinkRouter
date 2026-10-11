using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Application.UseCases;

/// <summary>
/// The functional core of the app: decides which browser to pre-select.
/// Pure: the same inputs always give the same output, with no I/O and no
/// hidden state. Loading the inputs from disk is the caller's job.
/// </summary>
public static class BrowserSuggestionService
{
    /// <summary>
    /// Picks which configured browser (if any) should be pre-selected for a
    /// domain, based only on the history it is given.
    /// </summary>
    /// <param name="domain">Domain of the clicked link, already normalized (lowercase, no "www.").</param>
    /// <param name="history">The full append-only history log.</param>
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

        // The browser picked most often for this domain wins.
        // On a tie, the one picked most recently wins.
        var best = history
            .Where(e => e.Domain == domain && knownBrowserIds.Contains(e.BrowserId))
            .GroupBy(e => e.BrowserId)
            .Select(g => new
            {
                BrowserId = g.Key,
                Count = g.Count(),
                LastUsedUtc = g.Max(e => e.OpenedAtUtc)
            })
            .OrderByDescending(x => x.Count)
            .ThenByDescending(x => x.LastUsedUtc)
            .FirstOrDefault();

        return best?.BrowserId;
    }
}

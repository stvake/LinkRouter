namespace LinkRouter.Core.Domain.Suggestion;

/// <summary>
/// Which history entries are kept (ADR-0026): per domain, only the
/// <see cref="BrowserSuggestionService.RecentChoicesConsidered"/> most recent
/// choices, the most the suggestion ever looks at. Anything older would only
/// be a record of which sites were opened when, so it is dropped.
/// Pure: no I/O.
/// </summary>
public static class HistoryTrim
{
    /// <returns>The entries to keep, in their original order.</returns>
    public static IReadOnlyList<LinkOpenedEvent> KeepRecent(IReadOnlyList<LinkOpenedEvent> history)
    {
        // Each entry's position in the list, so the kept ones can be returned in
        // their original order. Within a domain, the most recent first, in the same
        // order the suggestion uses (equal times keep their order in the list).
        var keptPositions = history
            .Select((entry, position) => (Entry: entry, Position: position))
            .GroupBy(x => x.Entry.Domain)
            .SelectMany(domain => domain
                .OrderByDescending(x => x.Entry.OpenedAtUtc)
                .Take(BrowserSuggestionService.RecentChoicesConsidered))
            .Select(x => x.Position)
            .ToHashSet();

        return history.Where((_, position) => keptPositions.Contains(position)).ToList();
    }
}

using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the history log and the list of excluded domains (domains that are
/// never pre-selected). Callers only see this interface, so the storage format
/// can change without touching Core.
/// </summary>
public interface IPreferenceStore
{
    IReadOnlyList<LinkOpenedEvent> LoadHistory();

    /// <summary>Adds one entry at the end, without rewriting the rest.</summary>
    void AppendHistoryEntry(LinkOpenedEvent entry);

    /// <summary>
    /// Replaces the whole history with these entries in one step, so it is
    /// never left half-written. Used to drop old entries (ADR-0026), and with
    /// no entries to clear the history.
    /// </summary>
    void ReplaceHistory(IReadOnlyList<LinkOpenedEvent> entries);

    IReadOnlySet<string> LoadExcludedDomains();

    void SetDomainExcluded(string domain, bool excluded);
}

using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the append-only history log and the list of excluded domains
/// (domains that are never pre-selected). Callers only see this interface, so
/// the storage format can change without touching Core.
/// </summary>
public interface IPreferenceStore
{
    IReadOnlyList<LinkOpenedEvent> LoadHistory();

    void AppendHistoryEntry(LinkOpenedEvent entry);

    IReadOnlySet<string> LoadExcludedDomains();

    void SetDomainExcluded(string domain, bool excluded);
}

using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory history and exclude list instead of files.</summary>
public sealed class FakePreferenceStore : IPreferenceStore
{
    public List<LinkOpenedEvent> History { get; } = new();
    public HashSet<string> Excluded { get; } = new();

    public IReadOnlyList<LinkOpenedEvent> LoadHistory() => History;

    public void AppendHistoryEntry(LinkOpenedEvent entry) => History.Add(entry);

    public IReadOnlySet<string> LoadExcludedDomains() => Excluded;

    public void SetDomainExcluded(string domain, bool excluded)
    {
        if (excluded) Excluded.Add(domain);
        else Excluded.Remove(domain);
    }
}

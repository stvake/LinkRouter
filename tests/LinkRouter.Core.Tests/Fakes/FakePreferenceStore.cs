using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory history and exclude list instead of files.</summary>
public sealed class FakePreferenceStore : IPreferenceStore
{
    public List<LinkOpenedEvent> History { get; } = new();
    public HashSet<string> Excluded { get; } = new();

    /// <summary>How often the whole history was rewritten (instead of appended to).</summary>
    public int ReplaceCount { get; private set; }

    /// <summary>A history that can't be written, e.g. in use: writes change nothing and return false.</summary>
    public bool FailHistoryWrites { get; set; }

    public IReadOnlyList<LinkOpenedEvent> LoadHistory() => History;

    public bool AppendHistoryEntry(LinkOpenedEvent entry)
    {
        if (FailHistoryWrites)
            return false;
        History.Add(entry);
        return true;
    }

    public bool ReplaceHistory(IReadOnlyList<LinkOpenedEvent> entries)
    {
        if (FailHistoryWrites)
            return false;
        var copy = entries.ToList(); // in case entries is History itself
        History.Clear();
        History.AddRange(copy);
        ReplaceCount++;
        return true;
    }

    public IReadOnlySet<string> LoadExcludedDomains() => Excluded;

    public void SetDomainExcluded(string domain, bool excluded)
    {
        if (excluded) Excluded.Add(domain);
        else Excluded.Remove(domain);
    }
}

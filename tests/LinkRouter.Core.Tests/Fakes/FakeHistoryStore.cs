using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory history instead of a file.</summary>
public sealed class FakeHistoryStore : IHistoryStore
{
    public List<LinkOpenedEvent> History { get; } = new();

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

}

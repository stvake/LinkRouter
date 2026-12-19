using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the history log (ADR-0009): the recent choices per domain
/// (ADR-0026). Separate from <see cref="IExcludedDomainsStore"/> (ADR-0030):
/// the history is written by every link click, so its reads and writes never
/// throw, unlike the other storage ports' (ADR-0032); the exclude list changes
/// only in the settings window.
/// </summary>
public interface IHistoryStore
{
    /// <returns>
    /// The history; empty if there is none, or if it can't be read right now
    /// (e.g. another popup is writing to it). Never a part of it: a caller may
    /// rewrite the history from what it read.
    /// </returns>
    IReadOnlyList<LinkOpenedEvent> LoadHistory();

    /// <summary>Adds one entry at the end, without rewriting the rest.</summary>
    /// <returns>False if it couldn't be written (e.g. the file is in use by another popup).</returns>
    bool AppendHistoryEntry(LinkOpenedEvent entry);

    /// <summary>
    /// Replaces the whole history with these entries in one step, so it is
    /// never left half-written. Used to drop old entries (ADR-0026), and with
    /// no entries to clear the history.
    /// </summary>
    /// <returns>False if it couldn't be written; the history is then unchanged.</returns>
    bool ReplaceHistory(IReadOnlyList<LinkOpenedEvent> entries);

}

using System.Text.Json;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IPreferenceStore"/>: the history log in
/// <c>history.jsonl</c> (JSON Lines: one entry per line; a new entry is
/// appended, and dropping old ones rewrites the file, ADR-0026)
/// and the exclude list in <c>excluded-domains.json</c> (a JSON array).
/// Damaged data never stops the app: a damaged history line is skipped, and a
/// damaged exclude list reads as the domains that could be read (possibly
/// none); the next write keeps a copy of it as
/// <c>excluded-domains.json.damaged</c> before replacing it.
/// </summary>
public sealed class JsonPreferenceStore : IPreferenceStore
{
    private readonly string _historyFilePath;
    private readonly string _excludeFilePath;
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public JsonPreferenceStore(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _historyFilePath = Path.Combine(dataDirectory, "history.jsonl");
        _excludeFilePath = Path.Combine(dataDirectory, "excluded-domains.json");
    }

    public IReadOnlyList<LinkOpenedEvent> LoadHistory()
    {
        try
        {
            return ReadHistory();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // E.g. another popup is appending to it right now: Windows doesn't let
            // a file be read while it is open for writing. Counts as no history
            // this once, rather than stopping the link from opening (ADR-0015).
            // Entries read before the failure are dropped too, so the caller
            // never rewrites the history from a part of it.
            return Array.Empty<LinkOpenedEvent>();
        }
    }

    private List<LinkOpenedEvent> ReadHistory()
    {
        var history = new List<LinkOpenedEvent>();
        if (!File.Exists(_historyFilePath))
            return history;

        foreach (var line in File.ReadLines(_historyFilePath))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                var entry = JsonSerializer.Deserialize<LinkOpenedEvent>(line);
                if (entry is not null)
                    history.Add(entry);
            }
            catch (JsonException)
            {
                // A damaged line (e.g. the app was killed mid-write) is skipped,
                // so one bad entry doesn't make the whole history unreadable.
            }
        }
        return history;
    }

    public bool AppendHistoryEntry(LinkOpenedEvent entry)
    {
        try
        {
            // One compact JSON object per line; nothing already in the file is rewritten.
            File.AppendAllText(_historyFilePath, JsonSerializer.Serialize(entry) + "\n");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false; // e.g. another popup is reading or rewriting the file right now
        }
    }

    public bool ReplaceHistory(IReadOnlyList<LinkOpenedEvent> entries)
    {
        // Damaged lines aren't carried over: every read skipped them anyway.
        var lines = string.Concat(entries.Select(e => JsonSerializer.Serialize(e) + "\n"));
        try
        {
            SafeFile.WriteAllTextAtomically(_historyFilePath, lines);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // E.g. on Windows, replacing a file another popup is reading fails.
            // The original is untouched: the new content only reached the temporary file.
            return false;
        }
    }

    public IReadOnlySet<string> LoadExcludedDomains() => ReadExcludedDomains().Domains;

    public void SetDomainExcluded(string domain, bool excluded)
    {
        var (domains, damaged) = ReadExcludedDomains();
        if (excluded) domains.Add(domain);
        else domains.Remove(domain);

        if (damaged)
            SafeFile.BackUpDamaged(_excludeFilePath);

        SafeFile.WriteAllTextAtomically(_excludeFilePath, JsonSerializer.Serialize(domains.ToList(), WriteOptions));
    }

    /// <summary>
    /// Reads the exclude list without ever changing the file.
    /// Unreadable JSON gives an empty set; blank entries are
    /// skipped. Either way the file is reported as damaged,
    /// so the next write backs it up first.
    /// </summary>
    private (HashSet<string> Domains, bool Damaged) ReadExcludedDomains()
    {
        if (!File.Exists(_excludeFilePath))
            return (new HashSet<string>(), false);

        List<string?>? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<List<string?>>(File.ReadAllText(_excludeFilePath));
        }
        catch (JsonException)
        {
            return (new HashSet<string>(), true);
        }

        if (parsed is null) // the file contains just "null"
            return (new HashSet<string>(), true);

        var valid = parsed.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d!).ToList();
        return (valid.ToHashSet(), valid.Count != parsed.Count);
    }
}

using System.Text.Json;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IPreferenceStore"/>: the history log in
/// <c>history.jsonl</c> (JSON Lines: one entry per line, only ever appended to)
/// and the exclude list in <c>excluded-domains.json</c> (a JSON array).
/// </summary>
public sealed class JsonPreferenceStore : IPreferenceStore
{
    private readonly string _historyFilePath;
    private readonly string _excludeFilePath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public JsonPreferenceStore(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _historyFilePath = Path.Combine(dataDirectory, "history.jsonl");
        _excludeFilePath = Path.Combine(dataDirectory, "excluded-domains.json");
    }

    public IReadOnlyList<LinkOpenedEvent> LoadHistory()
    {
        if (!File.Exists(_historyFilePath))
            return Array.Empty<LinkOpenedEvent>();

        var history = new List<LinkOpenedEvent>();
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

    public void AppendHistoryEntry(LinkOpenedEvent entry)
    {
        // One compact JSON object per line; nothing already in the file is rewritten.
        File.AppendAllText(_historyFilePath, JsonSerializer.Serialize(entry) + "\n");
    }

    public IReadOnlySet<string> LoadExcludedDomains()
    {
        if (!File.Exists(_excludeFilePath))
            return new HashSet<string>();

        var json = File.ReadAllText(_excludeFilePath);
        var list = JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>();
        return list.ToHashSet();
    }

    public void SetDomainExcluded(string domain, bool excluded)
    {
        var current = LoadExcludedDomains().ToHashSet();
        if (excluded) current.Add(domain);
        else current.Remove(domain);

        File.WriteAllText(_excludeFilePath, JsonSerializer.Serialize(current.ToList(), JsonOptions));
    }
}

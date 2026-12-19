using System.Text;
using System.Text.Json;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IHistoryStore"/>: the history log in
/// <c>history.jsonl</c> (JSON Lines: one entry per line; a new entry is
/// appended, and dropping old ones rewrites the file, ADR-0026).
/// A damaged line is skipped, and reading or writing never throws: a link
/// click must never fail because of the history (ADR-0015).
/// </summary>
public sealed class JsonHistoryStore : IHistoryStore
{
    private readonly string _historyFilePath;

    public JsonHistoryStore(string dataDirectory)
    {
        _historyFilePath = Path.Combine(dataDirectory, "history.jsonl");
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
            Directory.CreateDirectory(Path.GetDirectoryName(_historyFilePath)!);
            using var file = new FileStream(_historyFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);

            // One compact JSON object per line; nothing already in the file is rewritten.
            var line = JsonSerializer.Serialize(entry) + "\n";
            if (EndsMidLine(file))
                line = "\n" + line;

            file.Seek(0, SeekOrigin.End);
            file.Write(Encoding.UTF8.GetBytes(line));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false; // e.g. another popup is reading or rewriting the file right now
        }
    }

    /// <summary>
    /// The last line has no line break: the app was killed while appending it,
    /// or the file was edited by hand. An entry written right after it would
    /// become part of that line, and both would be unreadable.
    /// </summary>
    private static bool EndsMidLine(FileStream file)
    {
        if (file.Length == 0)
            return false;

        file.Seek(-1, SeekOrigin.End);
        return file.ReadByte() != '\n';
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
}

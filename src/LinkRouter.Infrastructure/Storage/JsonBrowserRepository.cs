using System.Text.Json;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IBrowserRepository"/>: the configured browser list
/// as a JSON array in <c>browsers.json</c>.
/// A damaged file never stops the app: reading returns the browsers that could
/// be read (possibly none), and the next write keeps a copy of the damaged file
/// as <c>browsers.json.damaged</c> before replacing it. A file that can't be
/// read or written at all is reported (<see cref="StorageErrors"/>).
/// </summary>
public sealed class JsonBrowserRepository : IBrowserRepository
{
    private readonly string _filePath;
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public JsonBrowserRepository(string dataDirectory)
    {
        _filePath = Path.Combine(dataDirectory, "browsers.json");
    }

    public IReadOnlyList<Browser> GetAll() => StorageErrors.Wrap(_filePath, () => Read().Browsers);

    // The file is written by the first Add, and every later write keeps it
    // (even as an empty list), so its existence says whether one was ever saved.
    public bool HasStoredList() => File.Exists(_filePath);

    public void Add(Browser browser) => StorageErrors.Wrap(_filePath, () =>
    {
        var (browsers, damaged) = Read();
        browsers.Add(browser);
        Save(browsers, damaged);
    });

    public void Replace(Browser browser) => StorageErrors.Wrap(_filePath, () =>
    {
        var (browsers, damaged) = Read();
        var index = browsers.FindIndex(b => b.Id == browser.Id);
        if (index < 0)
            return;

        browsers[index] = browser;
        Save(browsers, damaged);
    });

    public void Remove(string browserId) => StorageErrors.Wrap(_filePath, () =>
    {
        var (browsers, damaged) = Read();
        browsers.RemoveAll(b => b.Id == browserId);
        Save(browsers, damaged);
    });

    /// <summary>
    /// Reads the file without ever changing it (reads have no side effects,
    /// ADR-0010). Unreadable JSON gives an empty list; entries missing an id,
    /// name or executable path are skipped. Either way the file is reported as
    /// damaged, so the next write backs it up first.
    /// </summary>
    private (List<Browser> Browsers, bool Damaged) Read()
    {
        if (!File.Exists(_filePath))
            return (new List<Browser>(), false);

        List<Browser?>? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<List<Browser?>>(File.ReadAllText(_filePath));
        }
        catch (JsonException)
        {
            return (new List<Browser>(), true);
        }

        if (parsed is null) // the file contains just "null"
            return (new List<Browser>(), true);

        var valid = parsed
            .Where(b => b is not null
                        && !string.IsNullOrWhiteSpace(b.Id)
                        && !string.IsNullOrWhiteSpace(b.Name)
                        && !string.IsNullOrWhiteSpace(b.ExecutablePath))
            .Select(b => b!)
            .ToList();

        return (valid, valid.Count != parsed.Count);
    }

    private void Save(List<Browser> browsers, bool replacingDamagedFile)
    {
        if (replacingDamagedFile)
            SafeFile.BackUpDamaged(_filePath);

        SafeFile.WriteAllTextAtomically(_filePath, JsonSerializer.Serialize(browsers, WriteOptions));
    }
}

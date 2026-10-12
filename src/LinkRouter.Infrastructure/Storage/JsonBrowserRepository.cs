using System.Text.Json;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IBrowserRepository"/>: the configured browser list
/// as a JSON array in <c>browsers.json</c>.
/// </summary>
public sealed class JsonBrowserRepository : IBrowserRepository
{
    private readonly string _filePath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public JsonBrowserRepository(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _filePath = Path.Combine(dataDirectory, "browsers.json");
    }

    public IReadOnlyList<Browser> GetAll()
    {
        if (!File.Exists(_filePath))
            return Array.Empty<Browser>();

        var json = File.ReadAllText(_filePath);
        return JsonSerializer.Deserialize<List<Browser>>(json, JsonOptions) ?? new List<Browser>();
    }

    public void Add(Browser browser)
    {
        var current = GetAll().ToList();
        current.Add(browser);
        Save(current);
    }

    public void Remove(string browserId)
    {
        var current = GetAll().Where(b => b.Id != browserId).ToList();
        Save(current);
    }

    private void Save(List<Browser> browsers) =>
        File.WriteAllText(_filePath, JsonSerializer.Serialize(browsers, JsonOptions));
}

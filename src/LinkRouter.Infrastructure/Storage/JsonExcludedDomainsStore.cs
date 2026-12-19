using System.Text.Json;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Links;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IExcludedDomainsStore"/>: the exclude list in
/// <c>excluded-domains.json</c> (a JSON array). A damaged file never stops the
/// app: it reads as the domains that could be read (possibly none), and the
/// next write keeps a copy of it as <c>excluded-domains.json.damaged</c> before
/// replacing it (ADR-0015). A file that can't be read or written at all is
/// reported (<see cref="StorageErrors"/>).
/// </summary>
public sealed class JsonExcludedDomainsStore : IExcludedDomainsStore
{
    private readonly string _excludeFilePath;
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public JsonExcludedDomainsStore(string dataDirectory)
    {
        _excludeFilePath = Path.Combine(dataDirectory, "excluded-domains.json");
    }

    public IReadOnlySet<string> LoadExcludedDomains() =>
        StorageErrors.Wrap(_excludeFilePath, () => ReadExcludedDomains().Domains);

    public void SetDomainExcluded(string domain, bool excluded) => StorageErrors.Wrap(_excludeFilePath, () =>
    {
        var (domains, damaged) = ReadExcludedDomains();
        if (excluded) domains.Add(domain);
        else domains.Remove(domain);

        if (damaged)
            SafeFile.BackUpDamaged(_excludeFilePath);

        SafeFile.WriteAllTextAtomically(_excludeFilePath, JsonSerializer.Serialize(domains.ToList(), WriteOptions));
    });

    /// <summary>
    /// Reads the exclude list without ever changing the file.
    /// Unreadable JSON gives an empty set; blank entries are
    /// skipped. Either way the file is reported as damaged,
    /// so the next write backs it up first. Domains written by hand, or by a
    /// version that normalized them differently, get today's normalized form.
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

        var valid = parsed
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => SiteDomain.Normalize(d!))
            .Where(d => d.Length > 0)
            .ToList();
        return (valid.ToHashSet(), valid.Count != parsed.Count);
    }
}

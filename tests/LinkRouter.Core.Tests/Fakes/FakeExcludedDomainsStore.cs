using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory exclude list instead of a file.</summary>
public sealed class FakeExcludedDomainsStore : IExcludedDomainsStore
{
    public HashSet<string> Excluded { get; } = new();

    /// <summary>A list that can't be read, e.g. the file is in use: reading throws, like the real store.</summary>
    public bool FailLoads { get; set; }

    public IReadOnlySet<string> LoadExcludedDomains() =>
        FailLoads ? throw new StorageException("The exclude list can't be read.") : Excluded;

    public void SetDomainExcluded(string domain, bool excluded)
    {
        if (excluded) Excluded.Add(domain);
        else Excluded.Remove(domain);
    }
}

using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory exclude list instead of a file.</summary>
public sealed class FakeExcludedDomainsStore : IExcludedDomainsStore
{
    public HashSet<string> Excluded { get; } = new();

    public IReadOnlySet<string> LoadExcludedDomains() => Excluded;

    public void SetDomainExcluded(string domain, bool excluded)
    {
        if (excluded) Excluded.Add(domain);
        else Excluded.Remove(domain);
    }
}

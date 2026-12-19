namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the exclude list: domains that get no pre-selection unless a rule
/// gives one (the pre-selection order, ADR-0029). Changed only in
/// the settings window. Separate from <see cref="IHistoryStore"/> (ADR-0030).
/// Both methods throw <see cref="StorageException"/> if the list can't be read
/// or written right now (ADR-0032).
/// </summary>
public interface IExcludedDomainsStore
{
    /// <returns>The domains, normalized (<see cref="Domain.Links.SiteDomain"/>); empty if there are none. Never empty because the list couldn't be read.</returns>
    /// <exception cref="StorageException">The list can't be read right now.</exception>
    IReadOnlySet<string> LoadExcludedDomains();

    /// <exception cref="StorageException">The change can't be saved right now.</exception>
    void SetDomainExcluded(string domain, bool excluded);
}

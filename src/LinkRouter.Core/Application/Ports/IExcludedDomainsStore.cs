namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the exclude list: domains that get no pre-selection unless a rule
/// gives one (the pre-selection order, ADR-0029). Changed only in
/// the settings window. Separate from <see cref="IHistoryStore"/> (ADR-0030).
/// </summary>
public interface IExcludedDomainsStore
{
    IReadOnlySet<string> LoadExcludedDomains();

    void SetDomainExcluded(string domain, bool excluded);
}

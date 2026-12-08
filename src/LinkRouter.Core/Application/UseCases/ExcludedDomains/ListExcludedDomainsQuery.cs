using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.ExcludedDomains;

/// <summary>
/// Query (CQS): the excluded domains (never pre-selected), sorted
/// alphabetically for the settings window. No side effects.
/// </summary>
public sealed class ListExcludedDomainsQuery
{
    private readonly IExcludedDomainsStore _excludedDomains;

    public ListExcludedDomainsQuery(IExcludedDomainsStore excludedDomains)
    {
        _excludedDomains = excludedDomains;
    }

    public IReadOnlyList<string> Handle() =>
        _excludedDomains.LoadExcludedDomains().Order(StringComparer.Ordinal).ToList();
}

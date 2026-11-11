using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.ExcludedDomains;

/// <summary>
/// Query (CQS): the excluded domains (never pre-selected), sorted
/// alphabetically for the settings window. No side effects.
/// </summary>
public sealed class ListExcludedDomainsQuery
{
    private readonly IPreferenceStore _preferences;

    public ListExcludedDomainsQuery(IPreferenceStore preferences)
    {
        _preferences = preferences;
    }

    public IReadOnlyList<string> Handle() =>
        _preferences.LoadExcludedDomains().Order(StringComparer.Ordinal).ToList();
}

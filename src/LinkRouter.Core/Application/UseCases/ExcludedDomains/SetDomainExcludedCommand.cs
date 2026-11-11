using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.ExcludedDomains;

/// <summary>
/// Command (CQS): adds a domain to the exclude list, or removes it. The domain
/// must already be normalized (<see cref="LinkParser.ParseDomain"/>), so it
/// compares equal to the domains of clicked links.
/// </summary>
public sealed class SetDomainExcludedCommand
{
    private readonly IPreferenceStore _preferences;

    public SetDomainExcludedCommand(IPreferenceStore preferences)
    {
        _preferences = preferences;
    }

    public void Handle(string domain, bool excluded) => _preferences.SetDomainExcluded(domain, excluded);
}

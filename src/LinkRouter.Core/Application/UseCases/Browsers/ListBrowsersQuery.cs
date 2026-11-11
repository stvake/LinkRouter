using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Query (CQS): the configured browsers, in configured order, as the settings
/// window shows them. No side effects.
/// </summary>
public sealed class ListBrowsersQuery
{
    private readonly IBrowserRepository _browsers;

    public ListBrowsersQuery(IBrowserRepository browsers)
    {
        _browsers = browsers;
    }

    public IReadOnlyList<ConfiguredBrowserDto> Handle() =>
        _browsers.GetAll()
            .Select(b => new ConfiguredBrowserDto(b.Id, b.Name, b.ExecutablePath, b.IconPath))
            .ToList();
}

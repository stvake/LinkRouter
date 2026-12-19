using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>Domain browsers → the DTO the settings window gets (ADR-0007), for the queries that return one.</summary>
internal static class BrowserMapping
{
    // "this" makes it an extension method: it is called as browser.ToConfiguredDto().
    public static ConfiguredBrowserDto ToConfiguredDto(this Browser browser) =>
        new(browser.Id, browser.Name, browser.ExecutablePath, browser.IconPath);
}

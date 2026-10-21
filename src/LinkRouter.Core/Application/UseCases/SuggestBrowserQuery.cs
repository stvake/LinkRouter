using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Application.UseCases;

/// <summary>
/// Query (CQS): reads state and returns data, with no side effects.
/// Loads the inputs through the ports, lets the pure
/// <see cref="BrowserSuggestionService"/> decide, and returns the configured
/// browsers as DTOs with the suggested one marked.
/// </summary>
public sealed class SuggestBrowserQuery
{
    private readonly IBrowserRepository _browsers;
    private readonly IPreferenceStore _preferences;

    public SuggestBrowserQuery(IBrowserRepository browsers, IPreferenceStore preferences)
    {
        _browsers = browsers;
        _preferences = preferences;
    }

    /// <param name="link">The clicked link; null when the app was started without one.</param>
    /// <returns>All configured browsers, in configured order; at most one has IsSuggested = true.</returns>
    public IReadOnlyList<BrowserDto> Handle(LinkDto? link)
    {
        var configured = _browsers.GetAll();

        var suggestedId = link is null
            ? null // no link, so no domain to suggest a browser for
            : BrowserSuggestionService.SuggestBrowserId(
                link.Domain,
                _preferences.LoadHistory(),
                _preferences.LoadExcludedDomains(),
                configured.Select(b => b.Id).ToHashSet());

        return configured
            .Select(b => new BrowserDto(b.Id, b.Name, b.IconPath, IsSuggested: b.Id == suggestedId))
            .ToList();
    }
}

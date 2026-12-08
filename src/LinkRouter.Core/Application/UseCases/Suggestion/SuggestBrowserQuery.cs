using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.UseCases.Suggestion;

/// <summary>
/// Query (CQS): reads state and returns data, with no side effects.
/// Loads the inputs through the ports; the pure <see cref="Preselection.Decide"/>
/// decides (rules, then the exclude list, then the learned preference, ADR-0029).
/// Returns the configured browsers as DTOs with the pre-selected one marked.
/// </summary>
public sealed class SuggestBrowserQuery
{
    private readonly IBrowserRepository _browsers;
    private readonly IPreferenceStore _preferences;
    private readonly IRuleStore _rules;

    public SuggestBrowserQuery(IBrowserRepository browsers, IPreferenceStore preferences, IRuleStore rules)
    {
        _browsers = browsers;
        _preferences = preferences;
        _rules = rules;
    }

    /// <param name="link">The clicked link; null when the app was started without one.</param>
    /// <returns>All configured browsers, in configured order; at most one has IsSuggested = true.</returns>
    public IReadOnlyList<BrowserDto> Handle(LinkDto? link)
    {
        var configured = _browsers.GetAll();

        var suggestedId = link is null
            ? null // no link, so no domain to suggest a browser for
            : SuggestedBrowserId(link, configured);

        return configured
            .Select(b => new BrowserDto(b.Id, b.Name, b.IconPath, IsSuggested: b.Id == suggestedId))
            .ToList();
    }

    private string? SuggestedBrowserId(LinkDto link, IReadOnlyList<Browser> configured) =>
        Preselection.Decide(
            RuleParser.ParseRules(_rules.LoadRulesText()), // lines that don't parse are skipped
            _preferences.LoadExcludedDomains(),
            _preferences.LoadHistory(),
            link.Domain,
            link.Path,
            configured).BrowserId;
}

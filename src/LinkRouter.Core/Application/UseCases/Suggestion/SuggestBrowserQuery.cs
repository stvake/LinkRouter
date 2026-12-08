using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.UseCases.Suggestion;

/// <summary>
/// Query (CQS): reads state and returns data, with no side effects.
/// Loads the inputs through the ports and decides in two pure steps: the
/// user's rules first (<see cref="RuleEvaluator"/>, ADR-0021); only if no rule
/// decides, the learned preference (<see cref="BrowserSuggestionService"/>).
/// Returns the configured browsers as DTOs with the suggested one marked.
/// <see cref="RecordChoiceCommand"/> applies the same order to decide whether a
/// choice is recorded (ADR-0028); a change here belongs there too.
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

    private string? SuggestedBrowserId(LinkDto link, IReadOnlyList<Browser> configured)
    {
        // 1. The user's rules, from the top. Lines that don't parse are skipped.
        var rules = RuleParser.ParseRules(_rules.LoadRulesText());
        var match = RuleEvaluator.FindMatch(rules, link.Domain, link.Path, configured);
        if (match is not null)
            return match.BrowserId; // null for "-> exclude": no pre-selection, the history isn't asked

        // 2. No rule decided: the learned preference (ADR-0016): the exclude list
        //    first, then the majority of the recent choices. Neither applies when
        //    a rule decided above, so a rule naming a browser beats the exclude list.
        return BrowserSuggestionService.SuggestBrowserId(
            link.Domain,
            _preferences.LoadHistory(),
            _preferences.LoadExcludedDomains(),
            configured.Select(b => b.Id).ToHashSet()
            );
    }
}

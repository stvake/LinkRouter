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
    private readonly IHistoryStore _history;
    private readonly IExcludedDomainsStore _excludedDomains;
    private readonly IRuleStore _rules;

    public SuggestBrowserQuery(
        IBrowserRepository browsers,
        IHistoryStore history,
        IExcludedDomainsStore excludedDomains,
        IRuleStore rules)
    {
        _browsers = browsers;
        _history = history;
        _excludedDomains = excludedDomains;
        _rules = rules;
    }

    /// <param name="link">The clicked link; null when the app was started without one.</param>
    /// <returns>All configured browsers, in configured order; at most one has IsSuggested = true.</returns>
    /// <exception cref="StorageException">The browser list can't be read right now, so there is nothing to choose from.</exception>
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
        try
        {
            return Preselection.Decide(
                RuleParser.ParseRules(_rules.LoadRulesText()), // lines that don't parse are skipped
                _excludedDomains.LoadExcludedDomains(),
                _history.LoadHistory(),
                link.Domain,
                link.Path,
                configured).BrowserId;
        }
        catch (StorageException)
        {
            // The rules or the exclude list can't be read right now. Deciding
            // without them could pre-select what the user ruled out, so nothing
            // is pre-selected; the link can still be opened (ADR-0032).
            return null;
        }
    }
}

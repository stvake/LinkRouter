using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;

namespace LinkRouter.Core.Domain.Suggestion;

/// <summary>What decided a link's pre-selection, in the order they are checked.</summary>
public enum PreselectedBy
{
    Rule,              // a rule pre-selects a browser
    ExcludeRule,       // a rule says "-> exclude"
    ExcludeList,       // no rule decided, and the domain is on the exclude list
    LearnedPreference, // no rule decided and not excluded: the history decides (possibly nothing)
}

/// <summary>
/// A link's pre-selection: which browser, if any, and what decided it.
/// <see cref="Decide"/> is the one place that knows the order (ADR-0029):
/// the user's rules (ADR-0021), then the exclude list, then the learned
/// preference (<see cref="LearnedPreference"/>). Pure: no I/O, like its parts.
/// </summary>
/// <param name="DecidedBy">The step that decided.</param>
/// <param name="BrowserId">The browser to pre-select; null for none.</param>
public sealed record Preselection(PreselectedBy DecidedBy, string? BrowserId)
{
    /// <summary>
    /// The user excluded the link from pre-selection (by a rule or the exclude
    /// list); its choice isn't recorded either (ADR-0028).
    /// </summary>
    public bool IsExcluded => DecidedBy is PreselectedBy.ExcludeRule or PreselectedBy.ExcludeList;

    /// <param name="rules">The user's rules, in their order (already parsed; invalid lines skipped).</param>
    /// <param name="excludedDomains">Domains on the exclude list.</param>
    /// <param name="history">The history log, in any order.</param>
    /// <param name="domain">The link's domain, normalized (<see cref="Links.SiteDomain"/>); also the host the rules match.</param>
    /// <param name="path">The link's path, for <c>path(…)</c> rules.</param>
    /// <param name="configured">The configured browsers: rules name them, and history of removed ones is ignored.</param>
    public static Preselection Decide(
        IReadOnlyList<Rule> rules,
        IReadOnlySet<string> excludedDomains,
        IReadOnlyList<LinkOpenedEvent> history,
        string domain,
        string path,
        IReadOnlyList<Browser> configured)
    {
        // 1. The first rule that matches and can be applied decides, also for a
        //    domain on the exclude list.
        var match = RuleEvaluator.FindMatch(rules, domain, path, configured);
        if (match is not null)
            return match.BrowserId is null
                ? new Preselection(PreselectedBy.ExcludeRule, null)
                : new Preselection(PreselectedBy.Rule, match.BrowserId);

        // 2. No rule decided: the exclude list (exact domain).
        if (excludedDomains.Contains(domain))
            return new Preselection(PreselectedBy.ExcludeList, null);

        // 3. Otherwise the history: the majority of the recent choices, or nothing.
        var browserId = LearnedPreference.SuggestBrowserId(domain, history, configured.Select(b => b.Id).ToHashSet());
        return new Preselection(PreselectedBy.LearnedPreference, browserId);
    }
}

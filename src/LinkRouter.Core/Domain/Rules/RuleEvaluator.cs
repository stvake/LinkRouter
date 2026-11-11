using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// The rule that decided a link's pre-selection: the browser to pre-select,
/// or null for <c>-&gt; exclude</c>.
/// </summary>
public sealed record RuleMatch(Rule Rule, string? BrowserId);

/// <summary>
/// Applies rules to a link (ADR-0021). Pure, like the learned preference
/// (<see cref="BrowserSuggestionService"/>), which is consulted only when no
/// rule matches.
/// </summary>
public static class RuleEvaluator
{
    /// <param name="rules">In the user's order: the first rule that matches and can be applied wins.</param>
    /// <param name="host">The link's host, normalized like everywhere else (lowercase, no leading "www.").</param>
    /// <param name="path">The link's path, without the query or fragment.</param>
    /// <param name="configuredBrowsers">Rules name browsers by display name; it is resolved to an id here.</param>
    /// <returns>
    /// The deciding rule, or null if none matched. A rule naming a browser
    /// that isn't configured, or a name that several browsers share, is skipped
    /// and the next rule is tried.
    /// </returns>
    public static RuleMatch? FindMatch(
        IReadOnlyList<Rule> rules, string host, string path, 
        IReadOnlyList<Browser> configuredBrowsers)
    {
        foreach (var rule in rules)
        {
            if (!Matches(rule.When, host, path))
                continue;

            switch (rule.Action)
            {
                case Exclude:
                    return new RuleMatch(rule, BrowserId: null);

                case PreselectBrowser(var name):
                    var browserId = OnlyBrowserNamed(name, configuredBrowsers);
                    if (browserId is not null)
                        return new RuleMatch(rule, browserId);
                    break; // no browser, or several, with that name: try the next rule
            }
        }
        return null;
    }

    /// <summary>
    /// Walks the condition's syntax tree. Each record is taken apart by a
    /// positional pattern, e.g. <c>And(var left, var right)</c>.
    /// </summary>
    private static bool Matches(Condition condition, string host, string path) => condition switch
    {
        HostIs(var pattern) => GlobPattern.IsMatch(pattern, host),
        PathIs(var pattern) => GlobPattern.IsMatch(pattern, path),
        And(var left, var right) => Matches(left, host, path) && Matches(right, host, path),
        Or(var left, var right) => Matches(left, host, path) || Matches(right, host, path),
        Not(var operand) => !Matches(operand, host, path),
        _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, "Unknown condition type."),
    };

    /// <returns>The id of the one browser with this name (ignoring case), or null if there is none or several.</returns>
    private static string? OnlyBrowserNamed(string name, IReadOnlyList<Browser> browsers)
    {
        var named = browsers
            .Where(b => string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();
        return named.Count == 1 ? named[0].Id : null;
    }
}

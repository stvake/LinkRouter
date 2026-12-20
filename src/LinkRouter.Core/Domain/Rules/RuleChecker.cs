using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Domain.Rules;

/// <summary>Why a line of the rules is ignored when a link is opened.</summary>
/// <param name="Line">The line's number, counted from 1.</param>
/// <param name="Column">Where in the line the problem is, counted from 1; null if it is the rule as a whole.</param>
/// <param name="Message">What is wrong, for the user.</param>
public sealed record RuleProblem(int Line, int? Column, string Message);

/// <summary>
/// Finds the lines that opening a link silently ignores (ADR-0021), so that the
/// settings window can show them. It asks <see cref="RuleParser"/> and
/// <see cref="RuleEvaluator"/> themselves, so it reports exactly what they skip.
/// Pure: no I/O.
/// </summary>
public static class RuleChecker
{
    /// <param name="text">The rules text.</param>
    /// <param name="configuredBrowsers">The configured browsers, which rules name; null if they aren't known: names aren't checked then.</param>
    /// <returns>The problems in the order of the lines, one per line at most: the parser stops at a line's first mistake.</returns>
    public static IReadOnlyList<RuleProblem> Check(string text, IReadOnlyList<Browser>? configuredBrowsers)
    {
        var problems = new List<RuleProblem>();
        foreach (var line in RuleParser.ParseLines(text))
        {
            if (line.Error is { } error)
                problems.Add(new RuleProblem(line.Number, error.Column, error.Message));
            else if (configuredBrowsers is not null
                     && line.Rule?.Action is PreselectBrowser(var name)
                     && ProblemWithName(name, configuredBrowsers) is { } message)
                problems.Add(new RuleProblem(line.Number, Column: null, message));
        }
        return problems;
    }

    /// <returns>Why a rule naming this browser can't be applied; null if it can.</returns>
    private static string? ProblemWithName(string name, IReadOnlyList<Browser> configuredBrowsers) =>
        RuleEvaluator.BrowsersNamed(name, configuredBrowsers).Count switch
        {
            0 => $"no browser is called \"{name}\"",
            1 => null,
            _ => $"several browsers are called \"{name}\"",
        };
}

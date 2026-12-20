using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// Changes rule text in place, keeping everything else as the user wrote it.
/// Uses <see cref="RuleParser"/>'s tokenizer and parser, so it changes exactly
/// what the evaluator would read. Pure: no I/O.
/// </summary>
public static class RuleRewriter
{
    /// <summary>
    /// Makes the rules that pre-select <paramref name="oldName"/> (ignoring case,
    /// as the evaluator does) pre-select <paramref name="newName"/> instead
    /// (ADR-0025). Only the quoted name in those rules changes; everything else
    /// stays as written: other rules, comments, lines that aren't valid rules,
    /// spacing and line endings.
    /// Nothing changes if another browser has the old name too: rules naming it
    /// were skipped as ambiguous, and which of the browsers they meant is unknown.
    /// </summary>
    /// <param name="newName">The new name; it must not contain <c>"</c> (see <c>BrowserName</c>).</param>
    /// <param name="otherNames">The names of the other configured browsers.</param>
    /// <returns>The rewritten text; the same text if there was nothing to change.</returns>
    public static string RenameBrowser(string text, string oldName, string newName, IEnumerable<string> otherNames)
    {
        if (BrowserName.IsTaken(oldName, otherNames))
            return text;

        // Split on "\n" only: a "\r" from Windows line endings stays at the end
        // of its line (the tokenizer reads it as whitespace) and is joined back.
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
            lines[i] = RenameBrowserInLine(lines[i], oldName.Trim(), newName);
        return string.Join('\n', lines);
    }

    private static string RenameBrowserInLine(string line, string oldName, string newName)
    {
        List<RuleParser.Token> tokens;
        Rule rule;
        try
        {
            tokens = RuleParser.Tokenize(line);
            if (tokens[0].Kind == RuleParser.TokenKind.End)
                return line; // blank or a comment
            rule = new RuleParser.Parser(tokens).ParseRule();
        }
        catch (RuleSyntaxException)
        {
            return line; // not a valid rule: kept as written, like everywhere else
        }

        if (rule.Action is not PreselectBrowser browser
            || !BrowserName.AreSame(browser.BrowserName, oldName))
            return line;

        // A valid rule has exactly one name: its action. The token starts at the
        // opening quote, and a name can't contain a quote, so the next one closes it.
        var nameToken = tokens.Single(t => t.Kind == RuleParser.TokenKind.Name);
        var closingQuote = line.IndexOf('"', nameToken.Index + 1);
        return line[..nameToken.Index] + "\"" + newName + "\"" + line[(closingQuote + 1)..];
    }
}

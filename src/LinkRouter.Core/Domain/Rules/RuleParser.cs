using LinkRouter.Core.Domain.Links;

namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// Turns rule text into <see cref="Rule"/> syntax trees (ADR-0021). Pure: no
/// I/O. One rule per line; blank lines and <c>#</c> comments are skipped.
/// <code>
/// rule      := condition "->" action
/// action    := "exclude" | "Browser name"
/// condition := and-expr ("or" and-expr)*
/// and-expr  := unary ("and" unary)*
/// unary     := "not" unary | atom
/// atom      := host(pattern) | path(pattern) | "(" condition ")"
/// </code>
/// So <c>not</c> binds tightest, then <c>and</c>, then <c>or</c>.
/// Keywords ignore case. Two steps: a tokenizer cuts the line into tokens, then
/// a recursive-descent parser has one method per grammar rule above.
/// The tokenizer and the parser are internal, not private, so that
/// <see cref="RuleRewriter"/> can find what the evaluator would read.
/// </summary>
public static class RuleParser
{
    /// <summary>
    /// Parses a whole rules text. A line that can't be parsed is skipped, so
    /// one mistake never stops links from opening (ADR-0015, ADR-0021).
    /// </summary>
    public static IReadOnlyList<Rule> ParseRules(string text) =>
        ParseLines(text).Select(line => line.Rule).OfType<Rule>().ToList(); // OfType also drops the nulls

    /// <summary>One line of a rules text, parsed.</summary>
    /// <param name="Number">The line's number, counted from 1.</param>
    /// <param name="Rule">The rule; null for a blank line, a comment, or a line that can't be parsed.</param>
    /// <param name="Error">Why the line can't be parsed; null if it can.</param>
    internal sealed record ParsedLine(int Number, Rule? Rule, RuleSyntaxException? Error);

    /// <summary>
    /// Every line of a rules text: what <see cref="ParseRules"/> uses, and what
    /// <see cref="RuleChecker"/> reports, so the two always agree.
    /// </summary>
    internal static IEnumerable<ParsedLine> ParseLines(string text) =>
        text.Split('\n').Select((line, index) => ParseLine(line, index + 1)); // a "\r" left by Windows line endings is whitespace

    private static ParsedLine ParseLine(string line, int number)
    {
        try
        {
            return new ParsedLine(number, Parse(line), Error: null);
        }
        catch (RuleSyntaxException error)
        {
            return new ParsedLine(number, Rule: null, error);
        }
    }

    /// <summary>Parses one line.</summary>
    /// <returns>The rule, or null for a blank line or a comment.</returns>
    /// <exception cref="RuleSyntaxException">The line isn't a valid rule.</exception>
    public static Rule? Parse(string line)
    {
        var tokens = Tokenize(line);
        return tokens[0].Kind == TokenKind.End ? null : new Parser(tokens).ParseRule();
    }

    private const string ExpectedAction = "expected a browser name in quotes, or \"exclude\"";

    // ---- Tokenizer ----

    internal enum TokenKind { Host, Path, And, Or, Not, Exclude, LeftParen, RightParen, Arrow, Name, End }

    /// <param name="Text">The pattern for Host/Path, the name for Name.</param>
    /// <param name="Index">Where the token starts in the line, for error messages.</param>
    internal sealed record Token(TokenKind Kind, string Text, int Index);

    internal static List<Token> Tokenize(string line)
    {
        var tokens = new List<Token>();
        var i = 0;
        while (true)
        {
            while (i < line.Length && char.IsWhiteSpace(line[i]))
                i++;

            // The end of the line, or a comment, which runs to the end of the line.
            if (i >= line.Length || line[i] == '#')
            {
                tokens.Add(new Token(TokenKind.End, "", i));
                return tokens;
            }

            var start = i;
            var c = line[i];
            if (c == '(')
            {
                tokens.Add(new Token(TokenKind.LeftParen, "(", start));
                i++;
            }
            else if (c == ')')
            {
                tokens.Add(new Token(TokenKind.RightParen, ")", start));
                i++;
            }
            else if (c == '-' && i + 1 < line.Length && line[i + 1] == '>')
            {
                tokens.Add(new Token(TokenKind.Arrow, "->", start));
                i += 2;
            }
            else if (c == '"')
            {
                var closingQuote = line.IndexOf('"', i + 1);
                if (closingQuote < 0)
                    throw new RuleSyntaxException(start, "the browser name has no closing quote");

                var name = line[(i + 1)..closingQuote].Trim();
                if (name.Length == 0)
                    throw new RuleSyntaxException(start, "the browser name is empty");

                tokens.Add(new Token(TokenKind.Name, name, start));
                i = closingQuote + 1;
            }
            else if (char.IsLetter(c))
            {
                while (i < line.Length && char.IsLetter(line[i]))
                    i++;
                var word = line[start..i].ToLowerInvariant();

                if (word is "host" or "path")
                {
                    tokens.Add(ReadPattern(line, word, start, ref i));
                }
                else
                {
                    var kind = word switch
                    {
                        "and" => TokenKind.And,
                        "or" => TokenKind.Or,
                        "not" => TokenKind.Not,
                        "exclude" => TokenKind.Exclude,
                        _ => throw NotAToken($"unknown word \"{line[start..i]}\"", start, tokens),
                    };
                    tokens.Add(new Token(kind, word, start));
                }
            }
            else
            {
                throw NotAToken($"unexpected \"{c}\"", start, tokens);
            }
        }
    }

    /// <summary>
    /// The error for text that is no token. The parser never sees that line, so
    /// what belongs there is said here, going by the token before: a browser
    /// name without quotes and a site without <c>host(...)</c> are easy mistakes.
    /// </summary>
    private static RuleSyntaxException NotAToken(string problem, int index, List<Token> tokensBefore)
    {
        TokenKind? previous = tokensBefore.Count == 0 ? null : tokensBefore[^1].Kind;
        var message = previous switch
        {
            TokenKind.Arrow => ExpectedAction,
            null or TokenKind.And or TokenKind.Or or TokenKind.Not or TokenKind.LeftParen
                => $"{problem}, expected host(...) or path(...)",
            _ => problem,
        };
        return new RuleSyntaxException(index, message);
    }

    /// <summary>
    /// After <c>host</c> or <c>path</c>: the pattern is everything between the
    /// parentheses, taken as it is, since it may contain "*", ".", "/" and "-".
    /// </summary>
    private static Token ReadPattern(string line, string word, int start, ref int i)
    {
        var openParen = i;
        while (openParen < line.Length && char.IsWhiteSpace(line[openParen]))
            openParen++;
        if (openParen >= line.Length || line[openParen] != '(')
            throw new RuleSyntaxException(openParen, $"expected \"(\" after \"{word}\"");

        var closeParen = line.IndexOf(')', openParen + 1);
        if (closeParen < 0)
            throw new RuleSyntaxException(openParen, $"\"{word}(\" has no closing \")\"");

        var pattern = line[(openParen + 1)..closeParen].Trim();
        // A link's host is compared in its normalized form, so the pattern must have it too.
        if (word == "host")
            pattern = SiteDomain.Normalize(pattern);
        if (pattern.Length == 0)
            throw new RuleSyntaxException(openParen + 1, $"\"{word}()\" needs a pattern");

        i = closeParen + 1;
        return new Token(word == "host" ? TokenKind.Host : TokenKind.Path, pattern, start);
    }

    // ---- Recursive-descent parser: one method per grammar rule ----

    internal sealed class Parser
    {
        private readonly List<Token> _tokens;
        private int _position;

        public Parser(List<Token> tokens)
        {
            _tokens = tokens;
        }

        private Token Current => _tokens[_position];

        public Rule ParseRule()
        {
            var condition = ParseCondition();
            Expect(TokenKind.Arrow, "expected \"->\"");
            var action = ParseAction();
            Expect(TokenKind.End, "expected the end of the rule");
            return new Rule(condition, action);
        }

        // condition := and-expr ("or" and-expr)*
        private Condition ParseCondition()
        {
            var left = ParseAndExpression();
            while (Accept(TokenKind.Or))
                left = new Or(left, ParseAndExpression());
            return left;
        }

        // and-expr := unary ("and" unary)*
        private Condition ParseAndExpression()
        {
            var left = ParseUnary();
            while (Accept(TokenKind.And))
                left = new And(left, ParseUnary());
            return left;
        }

        // unary := "not" unary | atom
        private Condition ParseUnary() =>
            Accept(TokenKind.Not) ? new Not(ParseUnary()) : ParseAtom();

        // atom := host(pattern) | path(pattern) | "(" condition ")"
        private Condition ParseAtom()
        {
            var token = Current;
            switch (token.Kind)
            {
                case TokenKind.Host:
                    _position++;
                    return new HostIs(token.Text);
                case TokenKind.Path:
                    _position++;
                    return new PathIs(token.Text);
                case TokenKind.LeftParen:
                    _position++;
                    var inner = ParseCondition();
                    Expect(TokenKind.RightParen, "expected \")\"");
                    return inner;
                default:
                    throw new RuleSyntaxException(token.Index, "expected host(...), path(...), \"not\" or \"(\"");
            }
        }

        // action := "exclude" | "Browser name"
        private RuleAction ParseAction()
        {
            var token = Current;
            switch (token.Kind)
            {
                case TokenKind.Exclude:
                    _position++;
                    return new Exclude();
                case TokenKind.Name:
                    _position++;
                    return new PreselectBrowser(token.Text);
                default:
                    throw new RuleSyntaxException(token.Index, ExpectedAction);
            }
        }

        /// <summary>Moves past the current token if it is of this kind.</summary>
        private bool Accept(TokenKind kind)
        {
            if (Current.Kind != kind)
                return false;
            _position++;
            return true;
        }

        private void Expect(TokenKind kind, string message)
        {
            if (!Accept(kind))
                throw new RuleSyntaxException(Current.Index, message);
        }
    }
}

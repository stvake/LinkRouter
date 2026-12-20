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
/// Keywords ignore case. Two steps: <see cref="RuleTokenizer"/> cuts the line
/// into tokens, then a recursive-descent parser has one method per grammar rule
/// above. That parser is internal, not private, so that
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
        var tokens = RuleTokenizer.Tokenize(line);
        return tokens[0].Kind == TokenKind.End ? null : new Parser(tokens).ParseRule();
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
                    throw new RuleSyntaxException(token.Index, RuleTokenizer.ExpectedAction);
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

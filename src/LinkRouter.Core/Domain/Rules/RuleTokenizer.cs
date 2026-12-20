using LinkRouter.Core.Domain.Links;

namespace LinkRouter.Core.Domain.Rules;

internal enum TokenKind { Host, Path, And, Or, Not, Exclude, LeftParen, RightParen, Arrow, Name, End }

/// <summary>A piece of a rule line, e.g. <c>and</c>, <c>-&gt;</c> or a whole <c>host(pattern)</c>.</summary>
/// <param name="Text">The pattern for Host/Path, the name for Name.</param>
/// <param name="Index">Where the token starts in the line, for error messages.</param>
internal sealed record Token(TokenKind Kind, string Text, int Index);

/// <summary>
/// The first step of reading a rule: cuts a line into tokens, without checking
/// their order. <see cref="RuleParser"/> then builds the rule from them, and
/// <see cref="RuleRewriter"/> finds the browser name with them. Pure: no I/O.
/// </summary>
internal static class RuleTokenizer
{
    /// <summary>What belongs after <c>-&gt;</c>. Here because both steps can find it missing.</summary>
    internal const string ExpectedAction = "expected a browser name in quotes, or \"exclude\"";

    /// <returns>The tokens; the last one is always <see cref="TokenKind.End"/>, the only one for a blank line or a comment.</returns>
    /// <exception cref="RuleSyntaxException">Some of the text is no token.</exception>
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
}

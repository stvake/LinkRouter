using LinkRouter.Core.Domain.Rules;
using Xunit;

namespace LinkRouter.Core.Tests.Rules;

/// <summary>
/// Tests that rule text becomes the expected syntax tree. Records compare by
/// value, so a whole expected tree can be compared with Assert.Equal.
/// </summary>
public class RuleParserTests
{
    [Fact]
    public void HostCondition_WithBrowserName()
    {
        var rule = RuleParser.Parse("host(github.com) -> \"Google Chrome\"");

        Assert.Equal(new Rule(new HostIs("github.com"), new PreselectBrowser("Google Chrome")), rule);
    }

    [Fact]
    public void Exclude_IsAnAction()
    {
        var rule = RuleParser.Parse("host(*youtu*be*) -> exclude");

        Assert.Equal(new Rule(new HostIs("*youtu*be*"), new Exclude()), rule);
    }

    [Fact]
    public void Not_BindsTightest_ThenAnd_ThenOr()
    {
        var rule = RuleParser.Parse("host(a) or host(b) and not path(/c) -> exclude");

        var expected = new Or(new HostIs("a"), new And(new HostIs("b"), new Not(new PathIs("/c"))));
        Assert.Equal(expected, rule!.When);
    }

    [Fact]
    public void Parentheses_GroupFirst()
    {
        var rule = RuleParser.Parse("(host(a) or host(b)) and path(/c) -> exclude");

        var expected = new And(new Or(new HostIs("a"), new HostIs("b")), new PathIs("/c"));
        Assert.Equal(expected, rule!.When);
    }

    [Fact]
    public void Keywords_IgnoreCase()
    {
        var rule = RuleParser.Parse("HOST(a) AND Path(/x) -> EXCLUDE");

        Assert.Equal(new Rule(new And(new HostIs("a"), new PathIs("/x")), new Exclude()), rule);
    }

    [Fact]
    public void Spaces_AreTrimmed_AndHostPatternsAreNormalized()
    {
        var rule = RuleParser.Parse("host( www.GitHub.com ) -> \"  Tor Browser \"");

        Assert.Equal(new Rule(new HostIs("github.com"), new PreselectBrowser("Tor Browser")), rule);
    }

    [Fact]
    public void HostPattern_InPunycode_IsReadInReadableLetters()
    {
        // A link's host has readable letters by the time it is compared (SiteDomain).
        var rule = RuleParser.Parse("host(*.xn--80aikifvh.xn--j1amh) -> exclude");

        Assert.Equal(new Rule(new HostIs("*.приклад.укр"), new Exclude()), rule);
    }

    [Fact]
    public void Comment_EndsTheLine_ButAHashInsideAPatternIsKept()
    {
        var rule = RuleParser.Parse("path(/a#b) -> exclude # a note");

        Assert.Equal(new Rule(new PathIs("/a#b"), new Exclude()), rule);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("# a comment")]
    [InlineData("\r")] // what a blank line leaves with Windows line endings
    public void BlankLineOrComment_IsNoRule(string line)
    {
        Assert.Null(RuleParser.Parse(line));
    }

    [Theory]
    [InlineData("host(a)", 8)]                    // no "->"
    [InlineData("host(a) -> ", 12)]               // no action
    [InlineData("host(a) -> chrome", 12)]         // a browser name needs quotes
    [InlineData("host(a) -> \"Chrome", 12)]       // no closing quote
    [InlineData("host(a) -> \"\"", 12)]           // empty name
    [InlineData("host(a) -> exclude exclude", 20)] // something after the action
    [InlineData("host(a -> exclude", 5)]          // no closing ")"
    [InlineData("host() -> exclude", 6)]          // empty pattern
    [InlineData("host a -> exclude", 6)]          // no "(" after host
    [InlineData("host(a) and -> exclude", 13)]    // "and" without a right side
    [InlineData("(host(a) -> exclude", 10)]       // unclosed parenthesis
    [InlineData("hots(a) -> exclude", 1)]         // unknown word
    [InlineData("host(a) $ -> exclude", 9)]       // unexpected character
    public void InvalidRule_ReportsTheColumn(string line, int column)
    {
        var error = Assert.Throws<RuleSyntaxException>(() => RuleParser.Parse(line));

        Assert.Equal(column, error.Column);
    }

    [Theory]
    [InlineData("host(a) -> Google Chrome", "expected a browser name in quotes, or \"exclude\"")]
    [InlineData("host(a) -> Chrome\"", "expected a browser name in quotes, or \"exclude\"")] // no opening quote
    [InlineData("host(a) -> 'Chrome'", "expected a browser name in quotes, or \"exclude\"")]
    [InlineData("github.com -> exclude", "unknown word \"github\", expected host(...) or path(...)")]
    [InlineData("*.github.com -> exclude", "unexpected \"*\", expected host(...) or path(...)")]
    [InlineData("host(a) or github.com -> exclude", "unknown word \"github\", expected host(...) or path(...)")]
    [InlineData("host(a) foo -> exclude", "unknown word \"foo\"")] // neither a condition nor an action belongs here
    public void UnknownText_TheMessageSaysWhatBelongsThere(string line, string message)
    {
        var error = Assert.Throws<RuleSyntaxException>(() => RuleParser.Parse(line));

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void ParseRules_KeepsTheOrder_AndSkipsCommentsBlankAndInvalidLines()
    {
        const string text = "# my rules\r\nhost(a) -> exclude\r\nhost(b) -> chrome\r\n\r\npath(/x) -> \"Firefox\"\r\n";

        var rules = RuleParser.ParseRules(text);

        Assert.Equal(
            new[]
            {
                new Rule(new HostIs("a"), new Exclude()),
                new Rule(new PathIs("/x"), new PreselectBrowser("Firefox")),
            },
            rules);
    }
}

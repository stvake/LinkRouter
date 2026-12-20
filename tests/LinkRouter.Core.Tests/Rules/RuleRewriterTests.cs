using LinkRouter.Core.Domain.Rules;
using Xunit;

namespace LinkRouter.Core.Tests.Rules;

/// <summary>
/// RuleRewriter.RenameBrowser: only the quoted name of the rules that name the
/// browser changes; the rest of the text stays exactly as written (ADR-0025).
/// </summary>
public class RuleRewriterTests
{
    private static readonly string[] NoOthers = Array.Empty<string>();

    [Fact]
    public void RuleNamingTheBrowser_GetsTheNewName_AndKeepsTheRestOfTheLine()
    {
        var renamed = RuleRewriter.RenameBrowser("  host(a)  ->  \"Firefox\"   # for fun", "Firefox", "Play", NoOthers);

        Assert.Equal("  host(a)  ->  \"Play\"   # for fun", renamed);
    }

    [Fact]
    public void TheOldName_IsMatchedIgnoringCaseAndSpacesInsideTheQuotes()
    {
        var renamed = RuleRewriter.RenameBrowser("host(a) -> \"  firefox \"", "Firefox", "Play", NoOthers);

        Assert.Equal("host(a) -> \"Play\"", renamed);
    }

    [Fact]
    public void OtherBrowsers_Excludes_AndPatterns_AreLeftAlone()
    {
        const string text =
            "host(a) -> \"Google Chrome\"\n" +
            "host(b) -> exclude\n" +
            "host(firefox.com) and path(/Firefox/*) -> \"Chrome\"";

        Assert.Equal(text, RuleRewriter.RenameBrowser(text, "Firefox", "Play", NoOthers));
    }

    [Fact]
    public void CommentsAndInvalidLines_AreLeftAlone_EvenIfTheyMentionTheName()
    {
        const string text =
            "# host(a) -> \"Firefox\"\n" +
            "host(a -> \"Firefox\"\n" +       // no closing ")": not a valid rule
            "host(a) -> \"Firefox\" extra";   // not valid either

        Assert.Equal(text, RuleRewriter.RenameBrowser(text, "Firefox", "Play", NoOthers));
    }

    [Fact]
    public void EveryRuleNamingTheBrowser_IsRenamed_LineEndingsAndBlankLinesAreKept()
    {
        const string text = "host(a) -> \"Firefox\"\r\n\r\nhost(b) or not path(/x) -> \"Firefox\"\r\n";

        Assert.Equal(
            "host(a) -> \"Play\"\r\n\r\nhost(b) or not path(/x) -> \"Play\"\r\n",
            RuleRewriter.RenameBrowser(text, "Firefox", "Play", NoOthers));
    }

    [Fact]
    public void AnotherBrowserHasTheOldName_NothingChanges()
    {
        const string text = "host(a) -> \"Firefox\""; // skipped as ambiguous: which of the two it meant is unknown

        Assert.Equal(text, RuleRewriter.RenameBrowser(text, "Firefox", "Play", otherNames: new[] { "Chrome", "firefox" }));
    }

    [Fact]
    public void EmptyText_StaysEmpty()
    {
        Assert.Equal("", RuleRewriter.RenameBrowser("", "Firefox", "Play", NoOthers));
    }
}

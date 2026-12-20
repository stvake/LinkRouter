using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;
using Xunit;

namespace LinkRouter.Core.Tests.Rules;

/// <summary>Which lines are reported as ignored. What makes a line invalid is covered by RuleParserTests.</summary>
public class RuleCheckerTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", null);
    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/mozilla/firefox.exe", null);
    private static readonly Browser TorBrowser = new("firefox-2", "firefox", "/fake/tor/firefox.exe", null);

    private static IReadOnlyList<RuleProblem> Check(string text, params Browser[] browsers) => RuleChecker.Check(text, browsers);

    [Fact]
    public void RulesThatCanBeApplied_CommentsAndBlankLines_AreNoProblem()
    {
        const string text = "# my rules\r\n\r\nhost(a) -> \"google chrome\"\r\nhost(b) -> exclude # not here\r\n";

        Assert.Empty(Check(text, Chrome));
        Assert.Empty(Check("", Chrome));
    }

    [Fact]
    public void EveryInvalidLine_IsReported_WithItsLineAndColumn()
    {
        const string text = "host(a) -> chrome\r\nhost(b) -> exclude\r\n\r\nhost(c)";

        Assert.Equal(
            new[]
            {
                new RuleProblem(1, 12, "expected a browser name in quotes, or \"exclude\""),
                new RuleProblem(4, 8, "expected \"->\""),
            },
            Check(text, Chrome));
    }

    [Fact]
    public void RuleNamingABrowserThatIsntConfigured_IsReported()
    {
        Assert.Equal(
            new[] { new RuleProblem(2, null, "no browser is called \"Opera\"") },
            Check("host(a) -> \"Google Chrome\"\nhost(b) -> \"Opera\"", Chrome));
    }

    [Fact]
    public void RuleNamingSeveralBrowsers_IsReported()
    {
        Assert.Equal(
            new[] { new RuleProblem(1, null, "several browsers are called \"Firefox\"") },
            Check("host(a) -> \"Firefox\"", Firefox, TorBrowser));
    }

    [Fact]
    public void BrowsersNotKnown_OnlyTheSyntaxIsChecked()
    {
        var problem = Assert.Single(RuleChecker.Check("host(a) -> \"Opera\"\nhost(b", configuredBrowsers: null));

        Assert.Equal(2, problem.Line);
    }
}

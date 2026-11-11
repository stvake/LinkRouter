using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;
using Xunit;

namespace LinkRouter.Core.Tests.Rules;

/// <summary>
/// Tests which rule decides a link's pre-selection. Rules are written as text,
/// as the user writes them; the parser has its own tests.
/// </summary>
public class RuleEvaluatorTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", null);
    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/mozilla/firefox.exe", null);
    private static readonly Browser[] Browsers = { Chrome, Firefox };

    private static IReadOnlyList<Rule> Rules(params string[] lines) => RuleParser.ParseRules(string.Join("\n", lines));

    private static RuleMatch? Match(IReadOnlyList<Rule> rules, string host, string path = "/") =>
        RuleEvaluator.FindMatch(rules, host, path, Browsers);

    [Fact]
    public void FirstMatchingRule_Wins()
    {
        var rules = Rules(
            "host(*.github.com) -> \"Firefox\"",
            "host(*github.com) -> \"Google Chrome\"");

        Assert.Equal("firefox", Match(rules, "gist.github.com")?.BrowserId);
        Assert.Equal("chrome", Match(rules, "github.com")?.BrowserId);
    }

    [Fact]
    public void TheMatch_TellsWhichRuleDecided()
    {
        var rules = Rules("host(a.com) -> exclude", "host(b.com) -> exclude");

        Assert.Same(rules[1], Match(rules, "b.com")?.Rule);
    }

    [Fact]
    public void HostAndPath_BothHaveToMatch()
    {
        var rules = Rules("host(github.com) and path(/my-org/*) -> \"Google Chrome\"");

        Assert.Equal("chrome", Match(rules, "github.com", "/my-org/repo")?.BrowserId);
        Assert.Null(Match(rules, "github.com", "/someone-else/repo"));
    }

    [Fact]
    public void Or_EitherSideIsEnough()
    {
        var rules = Rules("host(youtube.com) or host(youtu.be) -> \"Firefox\"");

        Assert.Equal("firefox", Match(rules, "youtu.be", "/abc")?.BrowserId);
        Assert.Null(Match(rules, "vimeo.com"));
    }

    [Fact]
    public void Not_InvertsTheCondition()
    {
        var rules = Rules("host(*reddit.com) and not path(/r/programming/*) -> \"Firefox\"");

        Assert.Equal("firefox", Match(rules, "reddit.com", "/r/pics/top")?.BrowserId);
        Assert.Null(Match(rules, "old.reddit.com", "/r/programming/new"));
    }

    [Fact]
    public void Exclude_IsAMatchWithoutABrowser()
    {
        var match = Match(Rules("host(*youtu*be*) -> exclude"), "m.youtube.com", "/watch");

        Assert.NotNull(match);
        Assert.Null(match.BrowserId);
    }

    [Fact]
    public void NoMatchingRule_ReturnsNull()
    {
        Assert.Null(Match(Rules("host(github.com) -> exclude"), "gitlab.com"));
    }

    [Fact]
    public void BrowserName_IgnoresCase()
    {
        Assert.Equal("chrome", Match(Rules("host(a.com) -> \"google CHROME\""), "a.com")?.BrowserId);
    }

    [Fact]
    public void UnknownBrowserName_SkipsTheRule()
    {
        var rules = Rules(
            "host(a.com) -> \"Opera\"",
            "host(a.com) -> \"Firefox\"");

        Assert.Equal("firefox", Match(rules, "a.com")?.BrowserId);
    }

    [Fact]
    public void NameSharedByTwoBrowsers_SkipsTheRule()
    {
        var torBrowser = new Browser("firefox-2", "Firefox", "/fake/tor/firefox.exe", null);

        var match = RuleEvaluator.FindMatch(
            Rules("host(a.com) -> \"Firefox\""), "a.com", "/", new[] { Firefox, torBrowser });

        Assert.Null(match);
    }
}

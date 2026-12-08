using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;
using LinkRouter.Core.Domain.Suggestion;
using Xunit;

namespace LinkRouter.Core.Tests.Suggestion;

/// <summary>
/// The order of the pre-selection (ADR-0029, decision 24): rules, then the
/// exclude list, then the learned preference. Plain data, no fakes. Rules are
/// written as text, as the user writes them.
/// </summary>
public class PreselectionTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly Browser Chrome = new("chrome", "Chrome", "/fake/chrome", null);
    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/firefox", null);

    /// <summary>Firefox has the learned majority for github.com.</summary>
    private static readonly LinkOpenedEvent[] FirefoxHistory = { new("github.com", "firefox", Now.AddDays(-1)) };

    private static Preselection Decide(string rules = "", bool githubExcluded = false, string path = "/") =>
        Preselection.Decide(
            RuleParser.ParseRules(rules),
            githubExcluded ? new HashSet<string> { "github.com" } : new HashSet<string>(),
            FirefoxHistory,
            "github.com",
            path,
            new[] { Chrome, Firefox });

    [Fact]
    public void NoRule_NotExcluded_TheLearnedPreferenceDecides()
    {
        Assert.Equal(new Preselection(PreselectedBy.LearnedPreference, "firefox"), Decide());
    }

    [Fact]
    public void BrowserRule_WinsOverTheLearnedPreference()
    {
        Assert.Equal(new Preselection(PreselectedBy.Rule, "chrome"), Decide("host(github.com) -> \"Chrome\""));
    }

    [Fact]
    public void ExcludeRule_PreselectsNothing_DespiteTheHistory()
    {
        var preselection = Decide("host(*github*) -> exclude");

        Assert.Equal(new Preselection(PreselectedBy.ExcludeRule, null), preselection);
        Assert.True(preselection.IsExcluded);
    }

    [Fact]
    public void ExcludeList_PreselectsNothing_DespiteTheHistory()
    {
        var preselection = Decide(githubExcluded: true);

        Assert.Equal(new Preselection(PreselectedBy.ExcludeList, null), preselection);
        Assert.True(preselection.IsExcluded);
    }

    [Fact]
    public void BrowserRule_WinsOverTheExcludeList()
    {
        var preselection = Decide("host(github.com) -> \"Chrome\"", githubExcluded: true);

        Assert.Equal(new Preselection(PreselectedBy.Rule, "chrome"), preselection);
        Assert.False(preselection.IsExcluded);
    }

    [Fact]
    public void RuleNamingAnUnknownBrowser_FallsThrough()
    {
        Assert.Equal(new Preselection(PreselectedBy.LearnedPreference, "firefox"), Decide("host(github.com) -> \"Opera\""));
    }

    [Fact]
    public void PathRule_IsCheckedAgainstThePath()
    {
        const string rules = "path(/foo) -> \"Chrome\"";

        Assert.Equal("chrome", Decide(rules, path: "/foo").BrowserId);
        Assert.Equal(PreselectedBy.LearnedPreference, Decide(rules, path: "/bar").DecidedBy);
    }
}

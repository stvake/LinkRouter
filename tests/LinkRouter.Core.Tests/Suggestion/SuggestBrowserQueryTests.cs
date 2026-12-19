using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Suggestion;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Suggestion;

/// <summary>
/// Tests that the query loads its inputs through the ports (rules, exclude
/// list, history, the link's path) and marks the pre-selected browser. The
/// order of the pre-selection is covered by PreselectionTests, the learned
/// preference by LearnedPreferenceTests, the rule language by the tests in Rules/.
/// </summary>
public class SuggestBrowserQueryTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly Browser Chrome = new("chrome", "Chrome", "/fake/chrome", null);
    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/firefox", null);
    private static readonly LinkDto Link = new("https://github.com/foo", "github.com", "/foo", Now);

    private static FakeBrowserRepository ChromeAndFirefox()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        browsers.Add(Firefox);
        return browsers;
    }

    /// <summary>One earlier choice of Firefox for github.com: the learned majority.</summary>
    private static FakeHistoryStore FirefoxHistory()
    {
        var history = new FakeHistoryStore();
        history.AppendHistoryEntry(new LinkOpenedEvent("github.com", "firefox", Now.AddDays(-1)));
        return history;
    }

    [Fact]
    public void BrowserWithHistory_IsMarkedSuggested()
    {
        var query = new SuggestBrowserQuery(
            ChromeAndFirefox(), FirefoxHistory(), new FakeExcludedDomainsStore(), new FakeRuleStore());

        var result = query.Handle(Link);

        // All configured browsers come back, in configured order...
        Assert.Equal(new[] { "chrome", "firefox" }, result.Select(b => b.Id));
        // ...and only Firefox is marked.
        Assert.False(result[0].IsSuggested);
        Assert.True(result[1].IsSuggested);
    }

    [Fact]
    public void NoHistory_NothingMarkedSuggested()
    {
        var query = new SuggestBrowserQuery(
            ChromeAndFirefox(), new FakeHistoryStore(), new FakeExcludedDomainsStore(), new FakeRuleStore());

        var result = query.Handle(Link);

        Assert.Equal(2, result.Count);
        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    [Fact]
    public void ExcludedDomain_NothingMarkedSuggested()
    {
        var excludedDomains = new FakeExcludedDomainsStore();
        excludedDomains.SetDomainExcluded("github.com", true);
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), FirefoxHistory(), excludedDomains, new FakeRuleStore());

        var result = query.Handle(Link);

        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    [Fact]
    public void NoLink_AllBrowsersReturned_NothingMarkedSuggested()
    {
        var query = new SuggestBrowserQuery(
            ChromeAndFirefox(), new FakeHistoryStore(), new FakeExcludedDomainsStore(), new FakeRuleStore());

        var result = query.Handle(link: null); // the app was started without a link

        Assert.Equal(new[] { "chrome", "firefox" }, result.Select(b => b.Id));
        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    // ---- Rules (ADR-0021): checked before the learned preference ----

    /// <summary>Firefox has the learned majority for github.com; the rules are the test's.</summary>
    private static SuggestBrowserQuery QueryWithFirefoxHistory(string rules)
    {
        return new SuggestBrowserQuery(
            ChromeAndFirefox(), FirefoxHistory(), new FakeExcludedDomainsStore(), new FakeRuleStore { Text = rules });
    }

    private static string? SuggestedId(IReadOnlyList<BrowserDto> browsers) =>
        browsers.SingleOrDefault(b => b.IsSuggested)?.Id;

    [Fact]
    public void MatchingRule_WinsOverTheLearnedPreference()
    {
        var query = QueryWithFirefoxHistory("host(github.com) -> \"Chrome\"");

        Assert.Equal("chrome", SuggestedId(query.Handle(Link)));
    }

    [Fact]
    public void PathRule_IsCheckedAgainstTheLinksPath()
    {
        var query = QueryWithFirefoxHistory("path(/foo) -> \"Chrome\"\npath(/bar) -> exclude");
        var otherLink = new LinkDto("https://github.com/bar", "github.com", "/bar", Now);

        Assert.Equal("chrome", SuggestedId(query.Handle(Link)));
        Assert.Null(SuggestedId(query.Handle(otherLink)));
    }

    // ---- Data that can't be read right now (ADR-0032) ----

    [Theory]
    [InlineData(true, false)] // the rules
    [InlineData(false, true)] // the exclude list
    public void RulesOrExcludeListCantBeRead_AllBrowsersReturned_NothingMarkedSuggested(bool rulesFail, bool excludeListFails)
    {
        // The history alone would suggest Firefox, but the user may have excluded the link.
        var query = new SuggestBrowserQuery(
            ChromeAndFirefox(),
            FirefoxHistory(),
            new FakeExcludedDomainsStore { FailLoads = excludeListFails },
            new FakeRuleStore { FailLoads = rulesFail });

        var result = query.Handle(Link);

        Assert.Equal(new[] { "chrome", "firefox" }, result.Select(b => b.Id));
        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    [Fact]
    public void BrowserListCantBeRead_IsReported()
    {
        var browsers = ChromeAndFirefox();
        browsers.FailLoads = true;
        var query = new SuggestBrowserQuery(
            browsers, new FakeHistoryStore(), new FakeExcludedDomainsStore(), new FakeRuleStore());

        Assert.Throws<StorageException>(() => query.Handle(Link)); // not an empty list: that means "none configured"
    }
}

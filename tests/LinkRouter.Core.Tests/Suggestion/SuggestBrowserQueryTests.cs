using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Suggestion;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Suggestion;

/// <summary>
/// Tests that the query loads its inputs through the ports and marks the
/// suggested browser correctly, with the user's rules checked before the
/// learned preference. The suggestion rule itself is covered by
/// BrowserSuggestionServiceTests, the rule language by the tests in Rules/.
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

    [Fact]
    public void BrowserWithHistory_IsMarkedSuggested()
    {
        var preferences = new FakePreferenceStore();
        preferences.AppendHistoryEntry(new LinkOpenedEvent("github.com", "firefox", Now.AddDays(-1)));
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), preferences, new FakeRuleStore());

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
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), new FakePreferenceStore(), new FakeRuleStore());

        var result = query.Handle(Link);

        Assert.Equal(2, result.Count);
        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    [Fact]
    public void ExcludedDomain_NothingMarkedSuggested()
    {
        var preferences = new FakePreferenceStore();
        preferences.AppendHistoryEntry(new LinkOpenedEvent("github.com", "firefox", Now.AddDays(-1)));
        preferences.SetDomainExcluded("github.com", true);
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), preferences, new FakeRuleStore());

        var result = query.Handle(Link);

        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    [Fact]
    public void NoLink_AllBrowsersReturned_NothingMarkedSuggested()
    {
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), new FakePreferenceStore(), new FakeRuleStore());

        var result = query.Handle(link: null); // the app was started without a link

        Assert.Equal(new[] { "chrome", "firefox" }, result.Select(b => b.Id));
        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    // ---- Rules (ADR-0021): checked before the learned preference ----

    /// <summary>Firefox has the learned majority for github.com; the rules are the test's.</summary>
    private static SuggestBrowserQuery QueryWithFirefoxHistory(string rules)
    {
        var preferences = new FakePreferenceStore();
        preferences.AppendHistoryEntry(new LinkOpenedEvent("github.com", "firefox", Now.AddDays(-1)));
        return new SuggestBrowserQuery(ChromeAndFirefox(), preferences, new FakeRuleStore { Text = rules });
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
    public void ExcludeRule_LeavesNothingSuggested_DespiteTheHistory()
    {
        var query = QueryWithFirefoxHistory("host(*github*) -> exclude");

        Assert.Null(SuggestedId(query.Handle(Link)));
    }

    [Fact]
    public void NoMatchingRule_TheLearnedPreferenceDecides()
    {
        var query = QueryWithFirefoxHistory("host(gitlab.com) -> \"Chrome\"");

        Assert.Equal("firefox", SuggestedId(query.Handle(Link)));
    }

    [Fact]
    public void RuleNamingAnUnknownBrowser_FallsThroughToTheLearnedPreference()
    {
        var query = QueryWithFirefoxHistory("host(github.com) -> \"Opera\"");

        Assert.Equal("firefox", SuggestedId(query.Handle(Link)));
    }

    [Fact]
    public void BrowserRule_WinsOverTheExcludeList()
    {
        var preferences = new FakePreferenceStore();
        preferences.SetDomainExcluded("github.com", true); // the exclude list only stops the learned preference
        var query = new SuggestBrowserQuery(
            ChromeAndFirefox(), preferences, new FakeRuleStore { Text = "host(github.com) -> \"Chrome\"" });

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
}

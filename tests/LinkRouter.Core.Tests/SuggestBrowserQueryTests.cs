using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases;
using LinkRouter.Core.Domain;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests that the query loads its inputs through the ports and marks the
/// suggested browser correctly. The suggestion rule itself is covered by
/// BrowserSuggestionServiceTests.
/// </summary>
public class SuggestBrowserQueryTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly Browser Chrome = new("chrome", "Chrome", "/fake/chrome", null);
    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/firefox", null);
    private static readonly LinkDto Link = new("https://github.com/foo", "github.com", Now);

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
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), preferences);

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
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), new FakePreferenceStore());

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
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), preferences);

        var result = query.Handle(Link);

        Assert.All(result, b => Assert.False(b.IsSuggested));
    }

    [Fact]
    public void NoLink_AllBrowsersReturned_NothingMarkedSuggested()
    {
        var query = new SuggestBrowserQuery(ChromeAndFirefox(), new FakePreferenceStore());

        var result = query.Handle(link: null); // the app was started without a link

        Assert.Equal(new[] { "chrome", "firefox" }, result.Select(b => b.Id));
        Assert.All(result, b => Assert.False(b.IsSuggested));
    }
}

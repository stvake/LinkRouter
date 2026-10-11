using LinkRouter.Core.Application.UseCases;
using LinkRouter.Core.Domain;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests for the pure suggestion function.
/// </summary>
public class BrowserSuggestionServiceTests
{
    // A fixed point in time, so every run uses identical inputs.
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static readonly HashSet<string> KnownBrowsers = new() { "chrome", "firefox" };
    private static readonly HashSet<string> NoExclusions = new();

    [Fact]
    public void NoHistory_ReturnsNull()
    {
        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history: Array.Empty<LinkOpenedEvent>(), NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void MostFrequentBrowserForDomain_IsSuggested()
    {
        var history = new[]
        {
            new LinkOpenedEvent("github.com", "chrome", Now.AddDays(-3)),
            new LinkOpenedEvent("github.com", "chrome", Now.AddDays(-2)),
            new LinkOpenedEvent("github.com", "firefox", Now.AddDays(-1)),
        };

        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("chrome", result);
    }

    [Fact]
    public void TieBrokenByMostRecent()
    {
        var history = new[]
        {
            new LinkOpenedEvent("reddit.com", "chrome", Now.AddDays(-5)),
            new LinkOpenedEvent("reddit.com", "firefox", Now.AddDays(-1)),
        };

        var result = BrowserSuggestionService.SuggestBrowserId(
            "reddit.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("firefox", result);
    }

    [Fact]
    public void ExcludedDomain_NeverSuggestsEvenWithStrongHistory()
    {
        var history = new[]
        {
            new LinkOpenedEvent("www.virustotal.com", "chrome", Now.AddDays(-3)),
            new LinkOpenedEvent("www.virustotal.com", "chrome", Now.AddDays(-2)),
            new LinkOpenedEvent("www.virustotal.com", "chrome", Now.AddDays(-1)),
        };
        var excluded = new HashSet<string> { "www.virustotal.com" };

        var result = BrowserSuggestionService.SuggestBrowserId(
            "www.virustotal.com", history, excluded, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void HistoryForOtherDomain_IsIgnored()
    {
        var history = new[]
        {
            new LinkOpenedEvent("youtube.com", "firefox", Now),
        };

        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history, NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void SuggestionForRemovedBrowser_IsDiscarded()
    {
        // "opera" was chosen in the past but is no longer configured,
        // so it must not be suggested: the popup couldn't show it.
        var history = new[]
        {
            new LinkOpenedEvent("old-site.com", "opera", Now),
        };

        var result = BrowserSuggestionService.SuggestBrowserId(
            "old-site.com", history, NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }
}

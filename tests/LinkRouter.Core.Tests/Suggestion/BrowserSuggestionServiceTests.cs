using LinkRouter.Core.Domain.Suggestion;
using Xunit;

namespace LinkRouter.Core.Tests.Suggestion;

/// <summary>
/// Tests for the pure suggestion function.
/// </summary>
public class BrowserSuggestionServiceTests
{
    // A fixed point in time, so every run uses identical inputs.
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static readonly HashSet<string> KnownBrowsers = new() { "chrome", "firefox", "edge" };
    private static readonly HashSet<string> NoExclusions = new();

    /// <summary>One history entry per browser id, a day apart, oldest first.</summary>
    private static LinkOpenedEvent[] Choices(string domain, params string[] browserIdsOldestFirst) =>
        browserIdsOldestFirst
            .Select((id, i) => new LinkOpenedEvent(domain, id, Now.AddDays(i - browserIdsOldestFirst.Length)))
            .ToArray();

    [Fact]
    public void NoHistory_ReturnsNull()
    {
        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history: Array.Empty<LinkOpenedEvent>(), NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void MajorityOfRecentChoices_IsSuggested()
    {
        var history = Choices("github.com", "chrome", "chrome", "firefox"); // 2 of 3

        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("chrome", result);
    }

    [Fact]
    public void SingleChoice_IsSuggested()
    {
        var history = Choices("github.com", "firefox"); // 1 of 1

        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("firefox", result);
    }

    [Fact]
    public void EvenSplit_GivesNoSuggestion()
    {
        var history = Choices("reddit.com", "chrome", "firefox"); // 1 of 2 each: no majority

        var result = BrowserSuggestionService.SuggestBrowserId(
            "reddit.com", history, NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void NoMajorityInLastFive_GivesNoSuggestion()
    {
        var history = Choices("github.com", "chrome", "firefox", "chrome", "firefox", "edge"); // 2, 2, 1

        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history, NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void OnlyLastFiveChoicesCount_SoTheSuggestionFollowsAChangedHabit()
    {
        // Chrome was chosen far more often overall, but 3 of the last 5 choices are Firefox.
        var history = Choices("youtube.com",
            "chrome", "chrome", "chrome", "chrome", "chrome", "chrome",
            "firefox", "chrome", "firefox", "chrome", "firefox");

        var result = BrowserSuggestionService.SuggestBrowserId(
            "youtube.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("firefox", result);
    }

    [Fact]
    public void HistoryOrder_DoesNotMatter()
    {
        // Same choices as above, but not in time order: recency comes from the timestamps.
        var history = Choices("youtube.com",
            "chrome", "chrome", "chrome", "chrome", "chrome", "chrome",
            "firefox", "chrome", "firefox", "chrome", "firefox").Reverse().ToArray();

        var result = BrowserSuggestionService.SuggestBrowserId(
            "youtube.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("firefox", result);
    }

    [Fact]
    public void ExcludedDomain_NeverSuggestsEvenWithStrongHistory()
    {
        var history = Choices("www.virustotal.com", "chrome", "chrome", "chrome");
        var excluded = new HashSet<string> { "www.virustotal.com" };

        var result = BrowserSuggestionService.SuggestBrowserId(
            "www.virustotal.com", history, excluded, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void HistoryForOtherDomain_IsIgnored()
    {
        var history = Choices("youtube.com", "firefox");

        var result = BrowserSuggestionService.SuggestBrowserId(
            "github.com", history, NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void SuggestionForRemovedBrowser_IsDiscarded()
    {
        // "opera" was chosen in the past but is no longer configured,
        // so it must not be suggested: the popup couldn't show it.
        var history = Choices("old-site.com", "opera");

        var result = BrowserSuggestionService.SuggestBrowserId(
            "old-site.com", history, NoExclusions, KnownBrowsers);

        Assert.Null(result);
    }

    [Fact]
    public void RemovedBrowser_DoesNotTakeUpRecentPlaces()
    {
        // The 3 latest choices were a browser that has since been removed. They
        // are skipped, so the two Chrome choices before them decide (2 of 2).
        var history = Choices("old-site.com", "chrome", "chrome", "opera", "opera", "opera");

        var result = BrowserSuggestionService.SuggestBrowserId(
            "old-site.com", history, NoExclusions, KnownBrowsers);

        Assert.Equal("chrome", result);
    }
}

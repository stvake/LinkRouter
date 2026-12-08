using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Suggestion;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Suggestion;

/// <summary>
/// Tests the command through fakes.
/// </summary>
public class RecordChoiceCommandTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly Browser Chrome = new("chrome", "Chrome", "/fake/chrome", null);
    private static readonly LinkDto Link = new("https://github.com/foo", "github.com", "/foo", Now);

    [Fact]
    public void SuccessfulLaunch_LaunchesUrlAndAppendsHistoryEntry()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var preferences = new FakePreferenceStore();
        var launcher = new FakeBrowserLauncher { ShouldSucceed = true };
        var command = new RecordChoiceCommand(browsers, preferences, new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.True(result);

        // The right browser was launched with the right URL.
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Equal("https://github.com/foo", launcher.LastLaunch?.Url);

        // Exactly one history entry, describing this choice.
        var entry = Assert.Single(preferences.History);
        Assert.Equal("github.com", entry.Domain);
        Assert.Equal("chrome", entry.BrowserId);
        Assert.Equal(Now, entry.OpenedAtUtc);
    }

    [Fact]
    public void FailedLaunch_DoesNotAppendHistory()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var preferences = new FakePreferenceStore();
        var launcher = new FakeBrowserLauncher { ShouldSucceed = false }; // e.g. the executable was removed
        var command = new RecordChoiceCommand(browsers, preferences, new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.False(result);
        Assert.Empty(preferences.History);
    }

    [Fact]
    public void UnknownBrowserId_ReturnsFalseAndDoesNothing()
    {
        var browsers = new FakeBrowserRepository(); // empty: "chrome" isn't configured
        var preferences = new FakePreferenceStore();
        var launcher = new FakeBrowserLauncher();
        var command = new RecordChoiceCommand(browsers, preferences, new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.False(result);
        Assert.Null(launcher.LastLaunch);
        Assert.Empty(preferences.History);
    }

    [Fact]
    public void HistoryCantBeWritten_TheLaunchStillCountsAsDone()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var preferences = new FakePreferenceStore { FailHistoryWrites = true }; // e.g. another popup is using the file
        var launcher = new FakeBrowserLauncher();
        var command = new RecordChoiceCommand(browsers, preferences, new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.True(result); // the browser is open: the popup closes as usual
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(preferences.History);
    }

    // ---- Only the recent choices per domain are kept (ADR-0026) ----

    [Fact]
    public void FewChoicesForTheDomain_TheNewOneIsAppended_NothingIsRewritten()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var preferences = new FakePreferenceStore();
        var earlier = new LinkOpenedEvent("github.com", "chrome", Now.AddDays(-1));
        preferences.History.Add(earlier);
        var command = new RecordChoiceCommand(browsers, preferences, new FakeRuleStore(), new FakeBrowserLauncher());

        command.Handle(Link, "chrome");

        Assert.Equal(new[] { earlier, new LinkOpenedEvent("github.com", "chrome", Now) }, preferences.History);
        Assert.Equal(0, preferences.ReplaceCount);
    }

    [Fact]
    public void SixthChoiceForTheDomain_DropsItsOldestChoice_OtherDomainsStay()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var preferences = new FakePreferenceStore();
        var earlier = Enumerable.Range(1, 5) // 1 to 5 days ago, newest first
            .Select(day => new LinkOpenedEvent("github.com", "chrome", Now.AddDays(-day)))
            .ToList();
        var reddit = new LinkOpenedEvent("reddit.com", "chrome", Now.AddDays(-30));
        preferences.History.AddRange(earlier);
        preferences.History.Add(reddit);
        var command = new RecordChoiceCommand(browsers, preferences, new FakeRuleStore(), new FakeBrowserLauncher());

        command.Handle(Link, "chrome");

        // The choice from 5 days ago is gone; the order of the rest is kept.
        Assert.Equal(
            earlier.Take(4).Append(reddit).Append(new LinkOpenedEvent("github.com", "chrome", Now)),
            preferences.History);
        Assert.Equal(1, preferences.ReplaceCount);
    }

    // ---- Links excluded from pre-selection aren't recorded (ADR-0028) ----

    private static (FakePreferenceStore Preferences, FakeBrowserLauncher Launcher, RecordChoiceCommand Command)
        SetupWithRules(string rules)
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var preferences = new FakePreferenceStore();
        var launcher = new FakeBrowserLauncher();
        return (preferences, launcher,
            new RecordChoiceCommand(browsers, preferences, new FakeRuleStore { Text = rules }, launcher));
    }

    [Fact]
    public void ExcludedDomain_IsOpened_ButNotRecorded()
    {
        var (preferences, launcher, command) = SetupWithRules("");
        preferences.SetDomainExcluded("github.com", true);

        Assert.True(command.Handle(Link, "chrome"));
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(preferences.History);
    }

    [Fact]
    public void ExcludeRule_IsOpened_ButNotRecorded()
    {
        var (preferences, launcher, command) = SetupWithRules("host(github.com) -> exclude");

        Assert.True(command.Handle(Link, "chrome"));
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(preferences.History);
    }

    [Fact]
    public void BrowserRule_IsRecorded_EvenWhenTheDomainIsOnTheExcludeList()
    {
        // The same order as the pre-selection: a rule that decides comes before the exclude list.
        var (preferences, _, command) = SetupWithRules("host(github.com) -> \"Chrome\"");
        preferences.SetDomainExcluded("github.com", true);

        command.Handle(Link, "chrome");

        Assert.Single(preferences.History);
    }
}

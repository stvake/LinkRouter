using LinkRouter.Core.Application;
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
        var historyStore = new FakeHistoryStore();
        var launcher = new FakeBrowserLauncher { ShouldSucceed = true };
        var command = new RecordChoiceCommand(browsers, historyStore, new FakeExcludedDomainsStore(), new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.True(result);

        // The right browser was launched with the right URL.
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Equal("https://github.com/foo", launcher.LastLaunch?.Url);

        // Exactly one history entry, describing this choice.
        var entry = Assert.Single(historyStore.History);
        Assert.Equal("github.com", entry.Domain);
        Assert.Equal("chrome", entry.BrowserId);
        Assert.Equal(Now, entry.OpenedAtUtc);
    }

    [Fact]
    public void FailedLaunch_DoesNotAppendHistory()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var historyStore = new FakeHistoryStore();
        var launcher = new FakeBrowserLauncher { ShouldSucceed = false }; // e.g. the executable was removed
        var command = new RecordChoiceCommand(browsers, historyStore, new FakeExcludedDomainsStore(), new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.False(result);
        Assert.Empty(historyStore.History);
    }

    [Fact]
    public void UnknownBrowserId_ReturnsFalseAndDoesNothing()
    {
        var browsers = new FakeBrowserRepository(); // empty: "chrome" isn't configured
        var historyStore = new FakeHistoryStore();
        var launcher = new FakeBrowserLauncher();
        var command = new RecordChoiceCommand(browsers, historyStore, new FakeExcludedDomainsStore(), new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.False(result);
        Assert.Null(launcher.LastLaunch);
        Assert.Empty(historyStore.History);
    }

    [Fact]
    public void HistoryCantBeWritten_TheLaunchStillCountsAsDone()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var historyStore = new FakeHistoryStore { FailHistoryWrites = true }; // e.g. another popup is using the file
        var launcher = new FakeBrowserLauncher();
        var command = new RecordChoiceCommand(browsers, historyStore, new FakeExcludedDomainsStore(), new FakeRuleStore(), launcher);

        var result = command.Handle(Link, "chrome");

        Assert.True(result); // the browser is open: the popup closes as usual
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(historyStore.History);
    }

    // ---- Only the recent choices per domain are kept (ADR-0026) ----

    [Fact]
    public void FewChoicesForTheDomain_TheNewOneIsAppended_NothingIsRewritten()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var historyStore = new FakeHistoryStore();
        var earlier = new LinkOpenedEvent("github.com", "chrome", Now.AddDays(-1));
        historyStore.History.Add(earlier);
        var command = new RecordChoiceCommand(browsers, historyStore, new FakeExcludedDomainsStore(), new FakeRuleStore(), new FakeBrowserLauncher());

        command.Handle(Link, "chrome");

        Assert.Equal(new[] { earlier, new LinkOpenedEvent("github.com", "chrome", Now) }, historyStore.History);
        Assert.Equal(0, historyStore.ReplaceCount);
    }

    [Fact]
    public void SixthChoiceForTheDomain_DropsItsOldestChoice_OtherDomainsStay()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var historyStore = new FakeHistoryStore();
        var earlier = Enumerable.Range(1, 5) // 1 to 5 days ago, newest first
            .Select(day => new LinkOpenedEvent("github.com", "chrome", Now.AddDays(-day)))
            .ToList();
        var reddit = new LinkOpenedEvent("reddit.com", "chrome", Now.AddDays(-30));
        historyStore.History.AddRange(earlier);
        historyStore.History.Add(reddit);
        var command = new RecordChoiceCommand(browsers, historyStore, new FakeExcludedDomainsStore(), new FakeRuleStore(), new FakeBrowserLauncher());

        command.Handle(Link, "chrome");

        // The choice from 5 days ago is gone; the order of the rest is kept.
        Assert.Equal(
            earlier.Take(4).Append(reddit).Append(new LinkOpenedEvent("github.com", "chrome", Now)),
            historyStore.History);
        Assert.Equal(1, historyStore.ReplaceCount);
    }

    // ---- Links excluded from pre-selection aren't recorded (ADR-0028) ----

    private static (FakeHistoryStore History, FakeExcludedDomainsStore ExcludedDomains, FakeBrowserLauncher Launcher, RecordChoiceCommand Command)
        SetupWithRules(string rules)
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        var history = new FakeHistoryStore();
        var excludedDomains = new FakeExcludedDomainsStore();
        var launcher = new FakeBrowserLauncher();
        return (history, excludedDomains, launcher,
            new RecordChoiceCommand(browsers, history, excludedDomains, new FakeRuleStore { Text = rules }, launcher));
    }

    [Fact]
    public void ExcludedDomain_IsOpened_ButNotRecorded()
    {
        var (history, excludedDomains, launcher, command) = SetupWithRules("");
        excludedDomains.SetDomainExcluded("github.com", true);

        Assert.True(command.Handle(Link, "chrome"));
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(history.History);
    }

    [Fact]
    public void ExcludeRule_IsOpened_ButNotRecorded()
    {
        var (history, _, launcher, command) = SetupWithRules("host(github.com) -> exclude");

        Assert.True(command.Handle(Link, "chrome"));
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(history.History);
    }

    // ---- Data that can't be read right now (ADR-0032) ----

    [Theory]
    [InlineData(true, false)] // the rules
    [InlineData(false, true)] // the exclude list
    public void ExclusionsCantBeRead_IsOpened_ButNotRecorded(bool rulesFail, bool excludeListFails)
    {
        // Whether the user excluded the link is unknown, so it isn't recorded, to be safe.
        var browsers = new FakeBrowserRepository { Browsers = { Chrome } };
        var history = new FakeHistoryStore();
        var launcher = new FakeBrowserLauncher();
        var command = new RecordChoiceCommand(
            browsers,
            history,
            new FakeExcludedDomainsStore { FailLoads = excludeListFails },
            new FakeRuleStore { FailLoads = rulesFail },
            launcher);

        Assert.True(command.Handle(Link, "chrome")); // the browser is open: the popup closes as usual
        Assert.Equal(Chrome, launcher.LastLaunch?.Browser);
        Assert.Empty(history.History);
    }

    [Fact]
    public void BrowserListCantBeRead_IsReported_AndNothingIsLaunched()
    {
        var browsers = new FakeBrowserRepository { Browsers = { Chrome }, FailLoads = true };
        var launcher = new FakeBrowserLauncher();
        var command = new RecordChoiceCommand(
            browsers, new FakeHistoryStore(), new FakeExcludedDomainsStore(), new FakeRuleStore(), launcher);

        Assert.Throws<StorageException>(() => command.Handle(Link, "chrome"));
        Assert.Null(launcher.LastLaunch);
    }
}

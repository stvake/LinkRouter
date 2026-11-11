using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Suggestion;
using LinkRouter.Core.Domain.Browsers;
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
        var command = new RecordChoiceCommand(browsers, preferences, launcher);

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
        var command = new RecordChoiceCommand(browsers, preferences, launcher);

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
        var command = new RecordChoiceCommand(browsers, preferences, launcher);

        var result = command.Handle(Link, "chrome");

        Assert.False(result);
        Assert.Null(launcher.LastLaunch);
        Assert.Empty(preferences.History);
    }
}

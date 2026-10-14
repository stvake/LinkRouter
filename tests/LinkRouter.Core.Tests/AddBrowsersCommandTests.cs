using LinkRouter.Core.Application.UseCases;
using LinkRouter.Core.Domain;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests the command through fakes.
/// </summary>
public class AddBrowsersCommandTests
{
    private static readonly Browser Chrome = new("chrome", "Chrome", "/fake/chrome", null);
    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/firefox", null);

    [Fact]
    public void AddDetected_SavesEachBrowserWithItsIconPath()
    {
        var browsers = new FakeBrowserRepository();
        var detector = new FakeBrowserAutoDetector { Browsers = { Chrome, Firefox } };
        var extractor = new FakeIconExtractor
        {
            IconPathsById = { ["chrome"] = "icons/chrome.png", ["firefox"] = "icons/firefox.png" }
        };
        var command = new AddBrowsersCommand(browsers, detector, extractor);

        command.AddDetected();

        // Both saved, in detection order, with the icon path filled in.
        Assert.Equal(
            new[] { Chrome with { IconPath = "icons/chrome.png" }, Firefox with { IconPath = "icons/firefox.png" } },
            browsers.Browsers);

        // Each icon was extracted exactly once.
        Assert.Equal(new[] { "chrome", "firefox" }, extractor.RequestedIds);
    }

    [Fact]
    public void AddDetected_WhenIconExtractionFails_SavesBrowserWithoutIcon()
    {
        var browsers = new FakeBrowserRepository();
        var detector = new FakeBrowserAutoDetector { Browsers = { Chrome, Firefox } };
        var extractor = new FakeIconExtractor { IconPathsById = { ["chrome"] = "icons/chrome.png" } }; // none for firefox
        var command = new AddBrowsersCommand(browsers, detector, extractor);

        command.AddDetected();

        // A failed icon doesn't stop the browser from being added; the popup shows its name instead.
        Assert.Equal(2, browsers.Browsers.Count);
        Assert.Equal("icons/chrome.png", browsers.Browsers[0].IconPath);
        Assert.Null(browsers.Browsers[1].IconPath);
    }

    [Fact]
    public void AddDetected_SameIdDetectedTwice_KeepsTheFirst()
    {
        // e.g. Chrome found in both Program Files folders.
        var chrome64 = Chrome with { ExecutablePath = "/fake/program-files/chrome" };
        var chrome32 = Chrome with { ExecutablePath = "/fake/program-files-x86/chrome" };
        var browsers = new FakeBrowserRepository();
        var detector = new FakeBrowserAutoDetector { Browsers = { chrome64, chrome32 } };
        var extractor = new FakeIconExtractor();
        var command = new AddBrowsersCommand(browsers, detector, extractor);

        command.AddDetected();

        var saved = Assert.Single(browsers.Browsers);
        Assert.Equal("/fake/program-files/chrome", saved.ExecutablePath);
        Assert.Equal(new[] { "chrome" }, extractor.RequestedIds); // no icon extracted for the skipped one
    }

    [Fact]
    public void AddDetected_AlreadyConfiguredId_IsSkippedAndKept()
    {
        var configuredChrome = Chrome with { IconPath = "icons/chrome.png" };
        var browsers = new FakeBrowserRepository();
        browsers.Add(configuredChrome);
        var detector = new FakeBrowserAutoDetector
        {
            Browsers = { Chrome with { ExecutablePath = "/fake/elsewhere/chrome" }, Firefox }
        };
        var extractor = new FakeIconExtractor();
        var command = new AddBrowsersCommand(browsers, detector, extractor);

        command.AddDetected();

        // The configured Chrome is left exactly as it was; only Firefox is new.
        Assert.Equal(new[] { configuredChrome, Firefox }, browsers.Browsers);
        Assert.Equal(new[] { "firefox" }, extractor.RequestedIds);
    }

    [Fact]
    public void AddDetected_NothingDetected_SavesNothing()
    {
        var browsers = new FakeBrowserRepository();
        var detector = new FakeBrowserAutoDetector(); // finds no browsers
        var extractor = new FakeIconExtractor();
        var command = new AddBrowsersCommand(browsers, detector, extractor);

        command.AddDetected();

        Assert.Empty(browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }
}

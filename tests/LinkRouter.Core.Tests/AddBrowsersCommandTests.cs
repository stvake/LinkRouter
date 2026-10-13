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

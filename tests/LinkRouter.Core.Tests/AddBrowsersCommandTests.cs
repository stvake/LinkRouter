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
    private static readonly DetectedBrowser DetectedChrome = new("Google Chrome", "/fake/google/chrome.exe");
    private static readonly DetectedBrowser DetectedChromium = new("Chromium", "/fake/chromium/chrome.exe");
    private static readonly DetectedBrowser DetectedFirefox = new("Mozilla Firefox", "/fake/mozilla/firefox.exe");

    private static (FakeBrowserRepository Browsers, FakeIconExtractor Extractor, AddBrowsersCommand Command)
        Setup(IEnumerable<Browser> configured, params DetectedBrowser[] detected)
    {
        var browsers = new FakeBrowserRepository();
        browsers.Browsers.AddRange(configured);
        var detector = new FakeBrowserAutoDetector();
        detector.Browsers.AddRange(detected);
        var extractor = new FakeIconExtractor();
        return (browsers, extractor, new AddBrowsersCommand(browsers, detector, extractor));
    }

    [Fact]
    public void NewBrowsers_AreAddedWithIdsFromExecutableNamesAndIcons()
    {
        var (browsers, extractor, command) = Setup(Array.Empty<Browser>(), DetectedChrome, DetectedFirefox);
        extractor.IconPathsById["chrome"] = "icons/chrome.png";
        extractor.IconPathsById["firefox"] = "icons/firefox.png";

        command.AddDetected();

        Assert.Equal(
            new[]
            {
                new Browser("chrome", "Google Chrome", "/fake/google/chrome.exe", "icons/chrome.png"),
                new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", "icons/firefox.png"),
            },
            browsers.Browsers);
        Assert.Equal(new[] { "chrome", "firefox" }, extractor.RequestedIds); // each icon extracted once
    }

    [Fact]
    public void WhenIconExtractionFails_BrowserIsSavedWithoutIcon()
    {
        var (browsers, _, command) = Setup(Array.Empty<Browser>(), DetectedFirefox);

        command.AddDetected();

        Assert.Null(Assert.Single(browsers.Browsers).IconPath); // the popup shows the name instead
    }

    [Fact]
    public void NothingDetected_SavesNothing()
    {
        var (browsers, extractor, command) = Setup(Array.Empty<Browser>());

        command.AddDetected();

        Assert.Empty(browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void TwoBrowsersWithTheSameExecutableName_InOneRun_GetTheirOwnIds()
    {
        var (browsers, _, command) = Setup(Array.Empty<Browser>(), DetectedChrome, DetectedChromium);

        command.AddDetected();

        Assert.Equal(new[] { "chrome", "chrome-2" }, browsers.Browsers.Select(b => b.Id));
    }

    [Fact]
    public void SamePath_UpdatesTheIcon_KeepsIdNameAndPlace()
    {
        var configured = new[]
        {
            new Browser("chrome", "Work browser", "/fake/google/chrome.exe", "icons/old.png"),
            new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null),
        };
        var (browsers, extractor, command) = Setup(configured, DetectedChrome);
        extractor.IconPathsById["chrome"] = "icons/chrome.png";

        command.AddDetected();

        Assert.Equal(
            new[] { configured[0] with { IconPath = "icons/chrome.png" }, configured[1] },
            browsers.Browsers);
    }

    [Fact]
    public void MovedBrowser_SameExecutableName_UpdatesPathAndIcon_KeepsIdNameAndPlace()
    {
        var configured = new[]
        {
            new Browser("chrome", "Work browser", "/fake/old/chrome.exe", "icons/old.png"),
            new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null),
        };
        var (browsers, extractor, command) = Setup(configured, DetectedChrome);
        extractor.IconPathsById["chrome"] = "icons/chrome.png";

        command.AddDetected();

        Assert.Equal(
            new[]
            {
                new Browser("chrome", "Work browser", "/fake/google/chrome.exe", "icons/chrome.png"),
                configured[1],
            },
            browsers.Browsers);
    }

    [Fact]
    public void SeveralWithTheSameExecutableName_SamePathWins()
    {
        var configured = new[]
        {
            new Browser("chrome", "Google Chrome", "/fake/google/chrome.exe", null),
            new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null),
        };
        var (browsers, extractor, command) = Setup(configured, DetectedChromium);

        command.AddDetected();

        Assert.Equal(new[] { "chrome-2" }, extractor.RequestedIds); // only Chromium was touched
        Assert.Equal(configured, browsers.Browsers);
    }

    [Fact]
    public void SeveralWithTheSameExecutableName_NoPathMatch_TheOneWithTheSameNameIsUpdated()
    {
        var configured = new[]
        {
            new Browser("chrome", "Google Chrome", "/fake/old/google/chrome.exe", null),
            new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null),
        };
        var (browsers, _, command) = Setup(configured, DetectedChrome); // Chrome has moved

        command.AddDetected();

        Assert.Equal(
            new[] { configured[0] with { ExecutablePath = "/fake/google/chrome.exe" }, configured[1] },
            browsers.Browsers);
    }

    [Fact]
    public void SeveralWithTheSameExecutableName_NothingSinglesOneOut_NothingChanges()
    {
        var configured = new[]
        {
            new Browser("chrome", "Work", "/fake/a/chrome.exe", null),
            new Browser("chrome-2", "Play", "/fake/b/chrome.exe", null),
        };
        var (browsers, extractor, command) = Setup(configured, DetectedChrome); // neither path nor name matches

        command.AddDetected();

        Assert.Equal(configured, browsers.Browsers); // not updated, and not added a third time
        Assert.Empty(extractor.RequestedIds);
    }
}

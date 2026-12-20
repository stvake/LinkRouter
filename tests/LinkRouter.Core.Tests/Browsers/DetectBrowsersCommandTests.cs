using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>
/// Tests that the command gathers what the plan needs through the ports, and
/// saves its changes with their icons. What detection changes is covered by
/// DetectionPlanTests.
/// </summary>
public class DetectBrowsersCommandTests
{
    private static readonly DetectedBrowser DetectedChrome = new("Google Chrome", "/fake/google/chrome.exe");
    private static readonly DetectedBrowser DetectedFirefox = new("Mozilla Firefox", "/fake/mozilla/firefox.exe");

    private readonly FakeBrowserRepository _browsers = new();
    private readonly FakeHistoryStore _history = new();
    private readonly FakeBrowserAutoDetector _detector = new();
    private readonly FakeIconExtractor _extractor = new();
    private readonly FakeFileSystem _fileSystem = new(); // no file "exists" unless a test adds it

    private void Detect() =>
        new DetectBrowsersCommand(_browsers, _history, _detector, _extractor, _fileSystem).Handle();

    [Fact]
    public void NewBrowsers_AreSavedWithTheirIcons()
    {
        _detector.Browsers.AddRange(new[] { DetectedChrome, DetectedFirefox });
        _extractor.IconPathsById["chrome"] = "icons/chrome.png"; // none for Firefox: the popup shows its name instead

        Detect();

        Assert.Equal(
            new[]
            {
                new Browser("chrome", "Google Chrome", "/fake/google/chrome.exe", "icons/chrome.png"),
                new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null),
            },
            _browsers.Browsers);
        Assert.Equal(new[] { "chrome", "firefox" }, _extractor.RequestedIds); // each icon taken once
    }

    [Fact]
    public void ProgramGone_TheBrowserIsUpdated_WithAFreshIcon_InItsPlace()
    {
        var chrome = new Browser("chrome", "Work browser", "/fake/old/chrome.exe", "icons/old.png");
        var firefox = new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null);
        _browsers.Browsers.AddRange(new[] { chrome, firefox });
        _detector.Browsers.Add(DetectedChrome);
        _extractor.IconPathsById["chrome"] = "icons/chrome.png";

        Detect();

        Assert.Equal(
            new[] { chrome with { ExecutablePath = "/fake/google/chrome.exe", IconPath = "icons/chrome.png" }, firefox },
            _browsers.Browsers);
    }

    [Fact]
    public void ProgramStillThere_TheBrowserIsLeftAlone_AndTheFoundOneIsAdded()
    {
        var tor = new Browser("firefox-2", "Tor Browser", "/fake/tor/firefox.exe", "icons/firefox-2.png");
        _browsers.Browsers.Add(tor);
        _fileSystem.ExistingFiles.Add("/fake/tor/firefox.exe");
        _detector.Browsers.Add(DetectedFirefox);

        Detect();

        Assert.Equal(
            new[] { tor, new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null) },
            _browsers.Browsers);
        Assert.Equal(new[] { "firefox" }, _extractor.RequestedIds);
    }

    [Fact]
    public void IdsInTheHistory_CountAsTaken()
    {
        _history.History.Add(new LinkOpenedEvent("github.com", "chrome", new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        _detector.Browsers.Add(DetectedChrome);

        Detect();

        Assert.Equal("chrome-2", Assert.Single(_browsers.Browsers).Id);
    }
}

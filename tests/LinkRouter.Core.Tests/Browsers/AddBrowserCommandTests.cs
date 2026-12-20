using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>
/// Tests the command through fakes.
/// </summary>
public class AddBrowserCommandTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", null);

    private readonly FakeBrowserRepository _browsers = new();
    private readonly FakeHistoryStore _history = new();
    private readonly FakeIconExtractor _extractor = new();

    private void Add(string executablePath, string name, string? browserIdToUpdate = null) =>
        new AddBrowserCommand(_browsers, _history, _extractor).Handle(executablePath, name, browserIdToUpdate);

    [Fact]
    public void NewExecutable_IsAddedWithANewIdAndIcon()
    {
        _extractor.IconPathsById["vivaldi"] = "icons/vivaldi.png";

        Add("/fake/vivaldi/vivaldi.exe", "Vivaldi");

        Assert.Equal(
            new Browser("vivaldi", "Vivaldi", "/fake/vivaldi/vivaldi.exe", "icons/vivaldi.png"),
            Assert.Single(_browsers.Browsers));
    }

    [Fact]
    public void AsASeparateBrowser_GetsASuffixedId()
    {
        _browsers.Browsers.Add(Chrome);

        Add("/fake/chromium/chrome.exe", "Chromium");

        Assert.Equal(
            new[] { Chrome, new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null) },
            _browsers.Browsers);
    }

    [Fact]
    public void IdStillInTheHistory_IsNotGivenAgain()
    {
        // Chrome was removed, its choices are still in the history; Chromium is also chrome.exe (ADR-0027).
        _history.History.Add(new LinkOpenedEvent("github.com", "chrome", new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));

        Add("/fake/chromium/chrome.exe", "Chromium");

        Assert.Equal("chrome-2", Assert.Single(_browsers.Browsers).Id);
    }

    [Fact]
    public void UpdatingAChosenBrowser_ChangesPathAndIcon_KeepsIdNameAndPlace()
    {
        var firefox = new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null);
        _browsers.Browsers.AddRange(new[] { Chrome, firefox });
        _extractor.IconPathsById["chrome"] = "icons/chrome.png";

        Add("/fake/new/chrome.exe", "Work", browserIdToUpdate: "chrome");

        Assert.Equal( // the name is changed only with Edit
            new[] { Chrome with { ExecutablePath = "/fake/new/chrome.exe", IconPath = "icons/chrome.png" }, firefox },
            _browsers.Browsers);
    }

    [Fact]
    public void BrowserToUpdateIsGone_IsAddedInstead()
    {
        Add("/fake/new/chrome.exe", "Work", browserIdToUpdate: "chrome");

        Assert.Equal(new Browser("chrome", "Work", "/fake/new/chrome.exe", null), Assert.Single(_browsers.Browsers));
    }

    [Fact]
    public void BlankName_FallsBackToTheFileName()
    {
        Add("/fake/thorium/thorium.exe", "   ");

        Assert.Equal("thorium", Assert.Single(_browsers.Browsers).Name);
    }

    [Fact]
    public void AlreadyConfiguredPath_UpdatesThatBrowserInsteadOfAddingIt()
    {
        _browsers.Browsers.Add(Chrome);

        Add("/fake/google/chrome.exe", "Work");

        Assert.Equal(Chrome, Assert.Single(_browsers.Browsers)); // not configured twice, and not renamed
    }
}

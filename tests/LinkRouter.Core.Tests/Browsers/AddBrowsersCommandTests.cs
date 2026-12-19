using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>
/// Tests the command through fakes.
/// </summary>
public class AddBrowsersCommandTests
{
    private static readonly DetectedBrowser DetectedChrome = new("Google Chrome", "/fake/google/chrome.exe");
    private static readonly DetectedBrowser DetectedChromium = new("Chromium", "/fake/chromium/chrome.exe");
    private static readonly DetectedBrowser DetectedFirefox = new("Mozilla Firefox", "/fake/mozilla/firefox.exe");

    /// <summary>
    /// The command with fakes. No file "exists" unless a test adds it to
    /// FileSystem.ExistingFiles, so a configured browser whose path isn't
    /// detected again counts as moved.
    /// </summary>
    private static (FakeBrowserRepository Browsers, FakeIconExtractor Extractor, FakeFileSystem FileSystem, AddBrowsersCommand Command)
        Setup(IEnumerable<Browser> configured, params DetectedBrowser[] detected) =>
        SetupWithHistory(Array.Empty<LinkOpenedEvent>(), configured, detected);

    /// <summary>The same, with a history (e.g. choices of a browser removed since).</summary>
    private static (FakeBrowserRepository Browsers, FakeIconExtractor Extractor, FakeFileSystem FileSystem, AddBrowsersCommand Command)
        SetupWithHistory(IEnumerable<LinkOpenedEvent> history, IEnumerable<Browser> configured, params DetectedBrowser[] detected)
    {
        var browsers = new FakeBrowserRepository();
        browsers.Browsers.AddRange(configured);
        var historyStore = new FakeHistoryStore();
        historyStore.History.AddRange(history);
        var detector = new FakeBrowserAutoDetector();
        detector.Browsers.AddRange(detected);
        var extractor = new FakeIconExtractor();
        var fileSystem = new FakeFileSystem();
        return (browsers, extractor, fileSystem,
            new AddBrowsersCommand(browsers, historyStore, detector, extractor, fileSystem));
    }

    /// <summary>A choice of a browser with id "chrome", which is no longer configured.</summary>
    private static readonly LinkOpenedEvent RemovedChromesChoice =
        new("github.com", "chrome", new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void NewBrowsers_AreAddedWithIdsFromExecutableNamesAndIcons()
    {
        var (browsers, extractor, _, command) = Setup(Array.Empty<Browser>(), DetectedChrome, DetectedFirefox);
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
        var (browsers, _, _, command) = Setup(Array.Empty<Browser>(), DetectedFirefox);

        command.AddDetected();

        Assert.Null(Assert.Single(browsers.Browsers).IconPath); // the popup shows the name instead
    }

    [Fact]
    public void NothingDetected_SavesNothing()
    {
        var (browsers, extractor, _, command) = Setup(Array.Empty<Browser>());

        command.AddDetected();

        Assert.Empty(browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void TwoBrowsersWithTheSameExecutableName_InOneRun_GetTheirOwnIds()
    {
        var (browsers, _, _, command) = Setup(Array.Empty<Browser>(), DetectedChrome, DetectedChromium);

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
        var (browsers, extractor, _, command) = Setup(configured, DetectedChrome);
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
        var (browsers, extractor, _, command) = Setup(configured, DetectedChrome);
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
        var (browsers, extractor, _, command) = Setup(configured, DetectedChromium);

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
        var (browsers, _, _, command) = Setup(configured, DetectedChrome); // Chrome has moved

        command.AddDetected();

        Assert.Equal(
            new[] { configured[0] with { ExecutablePath = "/fake/google/chrome.exe" }, configured[1] },
            browsers.Browsers);
    }

    [Fact]
    public void SameExecutableName_ButItsExecutableStillExists_IsADifferentBrowser_SoANewOneIsAdded()
    {
        // Tor Browser was added by hand; its executable is also firefox.exe.
        var tor = new Browser("firefox-2", "Tor Browser", "/fake/tor/firefox.exe", "icons/firefox-2.png");
        var (browsers, extractor, fileSystem, command) = Setup(new[] { tor }, DetectedFirefox);
        fileSystem.ExistingFiles.Add("/fake/tor/firefox.exe"); // Tor is still installed: it hasn't moved

        command.AddDetected();

        // Tor is left exactly as it was; Firefox becomes its own entry.
        Assert.Equal(
            new[] { tor, new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null) },
            browsers.Browsers);
        Assert.Equal(new[] { "firefox" }, extractor.RequestedIds);
    }

    [Fact]
    public void SeveralWithTheSameExecutableName_OnlyTheMovedOneCounts()
    {
        var configured = new[]
        {
            new Browser("chrome", "Work", "/fake/old/chrome.exe", null),              // gone: moved
            new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null),   // still there
        };
        var (browsers, _, fileSystem, command) = Setup(configured, DetectedChrome);
        fileSystem.ExistingFiles.Add("/fake/chromium/chrome.exe");

        command.AddDetected();

        // The moved one is updated even though its name ("Work") differs.
        Assert.Equal(
            new[] { configured[0] with { ExecutablePath = "/fake/google/chrome.exe" }, configured[1] },
            browsers.Browsers);
    }

    [Fact]
    public void SeveralMovedWithTheSameExecutableName_NothingSinglesOneOut_NothingChanges()
    {
        var configured = new[]
        {
            new Browser("chrome", "Work", "/fake/a/chrome.exe", null),
            new Browser("chrome-2", "Play", "/fake/b/chrome.exe", null),
        };
        var (browsers, extractor, _, command) = Setup(configured, DetectedChrome); // both gone; neither path nor name matches

        command.AddDetected();

        Assert.Equal(configured, browsers.Browsers); // not updated, and not added a third time
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void NewBrowserWhoseNameIsTaken_GetsANumber()
    {
        // Firefox installed twice on Linux: the distribution's package, then Flatpak's.
        // With one name for both, rules naming "Firefox" would stop working.
        var package = new Browser("firefox", "Firefox", "/usr/bin/firefox", null);
        var flatpak = new DetectedBrowser("Firefox", "/var/lib/flatpak/exports/bin/org.mozilla.firefox");
        var (browsers, _, _, command) = Setup(new[] { package }, flatpak);

        command.AddDetected();

        Assert.Equal(
            new[] { package, new Browser("org.mozilla.firefox", "Firefox (2)", flatpak.ExecutablePath, null) },
            browsers.Browsers);
    }

    [Fact]
    public void IdStillInTheHistory_IsNotGivenAgain()
    {
        // Chrome was removed, but its choices are still in the history: a newly
        // detected Chrome mustn't take them over (ADR-0027).
        var (browsers, _, _, command) = SetupWithHistory(new[] { RemovedChromesChoice }, Array.Empty<Browser>(), DetectedChrome);

        command.AddDetected();

        Assert.Equal("chrome-2", Assert.Single(browsers.Browsers).Id);
    }

    // ---- AddManually ----

    [Fact]
    public void AddManually_IdStillInTheHistory_IsNotGivenAgain()
    {
        // The case that made it matter: Chromium, also chrome.exe, added after Chrome was removed.
        var (browsers, _, _, command) = SetupWithHistory(new[] { RemovedChromesChoice }, Array.Empty<Browser>());

        command.AddManually("/fake/chromium/chrome.exe", "Chromium", browserIdToUpdate: null);

        Assert.Equal("chrome-2", Assert.Single(browsers.Browsers).Id);
    }

    [Fact]
    public void AddManually_NewExecutable_IsAddedWithANewIdAndIcon()
    {
        var (browsers, extractor, _, command) = Setup(Array.Empty<Browser>());
        extractor.IconPathsById["vivaldi"] = "icons/vivaldi.png";

        command.AddManually("/fake/vivaldi/vivaldi.exe", "Vivaldi", browserIdToUpdate: null);

        Assert.Equal(
            new Browser("vivaldi", "Vivaldi", "/fake/vivaldi/vivaldi.exe", "icons/vivaldi.png"),
            Assert.Single(browsers.Browsers));
    }

    [Fact]
    public void AddManually_AsASeparateBrowser_GetsASuffixedId()
    {
        var chrome = new Browser("chrome", "Google Chrome", "/fake/google/chrome.exe", null);
        var (browsers, _, _, command) = Setup(new[] { chrome });

        command.AddManually("/fake/chromium/chrome.exe", "Chromium", browserIdToUpdate: null);

        Assert.Equal(
            new[] { chrome, new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null) },
            browsers.Browsers);
    }

    [Fact]
    public void AddManually_UpdatingAChosenBrowser_ChangesPathAndIcon_KeepsIdNameAndPlace()
    {
        var configured = new[]
        {
            new Browser("chrome", "Google Chrome", "/fake/old/chrome.exe", "icons/old.png"),
            new Browser("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null),
        };
        var (browsers, extractor, _, command) = Setup(configured);
        extractor.IconPathsById["chrome"] = "icons/chrome.png";

        command.AddManually("/fake/new/chrome.exe", "Work", browserIdToUpdate: "chrome");

        Assert.Equal( // the name is changed only with Edit
            new[] { new Browser("chrome", "Google Chrome", "/fake/new/chrome.exe", "icons/chrome.png"), configured[1] },
            browsers.Browsers);
    }

    [Fact]
    public void AddManually_BlankName_FallsBackToTheFileName()
    {
        var (browsers, _, _, command) = Setup(Array.Empty<Browser>());

        command.AddManually("/fake/thorium/thorium.exe", "   ", browserIdToUpdate: null);

        Assert.Equal("thorium", Assert.Single(browsers.Browsers).Name);
    }

    [Fact]
    public void AddManually_AlreadyConfiguredPath_UpdatesThatBrowserInsteadOfAddingIt()
    {
        var chrome = new Browser("chrome", "Google Chrome", "/fake/google/chrome.exe", null);
        var (browsers, _, _, command) = Setup(new[] { chrome });

        command.AddManually("/fake/google/chrome.exe", "Work", browserIdToUpdate: null);

        Assert.Equal(chrome, Assert.Single(browsers.Browsers)); // not configured twice, and not renamed
    }
}

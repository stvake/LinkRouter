using LinkRouter.Core.Domain.Browsers;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>What detection adds and updates. Plain data, no fakes.</summary>
public class DetectionPlanTests
{
    private static readonly DetectedBrowser FoundChrome = new("Google Chrome", "/fake/google/chrome.exe");
    private static readonly DetectedBrowser FoundChromium = new("Chromium", "/fake/chromium/chrome.exe");
    private static readonly DetectedBrowser FoundFirefox = new("Mozilla Firefox", "/fake/mozilla/firefox.exe");

    private static readonly string[] None = Array.Empty<string>();

    private static IReadOnlyList<DetectionChange> Decide(
        Browser[] configured, DetectedBrowser[] detected, string[] goneIds, string[]? historyIds = null) =>
        DetectionPlan.Decide(configured, detected, goneIds.ToHashSet(), historyIds ?? None);

    private static DetectionChange Added(string id, string name, string path) =>
        new(new Browser(id, name, path, IconPath: null), IsNew: true);

    private static DetectionChange Updated(Browser browser) => new(browser, IsNew: false);

    [Fact]
    public void NewBrowsers_AreAdded_WithIdsFromExecutableNames()
    {
        var changes = Decide(Array.Empty<Browser>(), new[] { FoundChrome, FoundFirefox }, goneIds: None);

        Assert.Equal(
            new[]
            {
                Added("chrome", "Google Chrome", "/fake/google/chrome.exe"),
                Added("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe"),
            },
            changes);
    }

    [Fact]
    public void NothingFound_ChangesNothing_EvenIfAConfiguredBrowserIsGone()
    {
        var chrome = new Browser("chrome", "Google Chrome", "/fake/google/chrome.exe", null);

        Assert.Empty(Decide(new[] { chrome }, Array.Empty<DetectedBrowser>(), goneIds: new[] { "chrome" }));
    }

    [Fact]
    public void TwoBrowsersWithTheSameExecutableName_InOneRun_GetTheirOwnIds()
    {
        var changes = Decide(Array.Empty<Browser>(), new[] { FoundChrome, FoundChromium }, goneIds: None);

        Assert.Equal(new[] { "chrome", "chrome-2" }, changes.Select(c => c.Browser.Id));
        Assert.All(changes, c => Assert.True(c.IsNew));
    }

    [Fact]
    public void SamePath_IsUpdated_KeepsIdAndName()
    {
        var chrome = new Browser("chrome", "Work browser", "/fake/google/chrome.exe", "icons/chrome.png");

        Assert.Equal(new[] { Updated(chrome) }, Decide(new[] { chrome }, new[] { FoundChrome }, goneIds: None));
    }

    [Fact]
    public void Moved_SameExecutableNameAndGone_GetsTheNewPath_KeepsIdAndName()
    {
        var chrome = new Browser("chrome", "Work browser", "/fake/old/chrome.exe", null);

        Assert.Equal(
            new[] { Updated(chrome with { ExecutablePath = "/fake/google/chrome.exe" }) },
            Decide(new[] { chrome }, new[] { FoundChrome }, goneIds: new[] { "chrome" }));
    }

    [Fact]
    public void SameExecutableName_ButStillThere_IsADifferentBrowser_SoANewOneIsAdded()
    {
        // Tor Browser was added by hand; its executable is also firefox.exe.
        var tor = new Browser("firefox-2", "Tor Browser", "/fake/tor/firefox.exe", null);

        Assert.Equal(
            new[] { Added("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe") },
            Decide(new[] { tor }, new[] { FoundFirefox }, goneIds: None));
    }

    [Fact]
    public void SeveralWithTheSameExecutableName_SamePathWins()
    {
        var chrome = new Browser("chrome", "Google Chrome", "/fake/old/chrome.exe", null);
        var chromium = new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null);

        Assert.Equal(
            new[] { Updated(chromium) },
            Decide(new[] { chrome, chromium }, new[] { FoundChromium }, goneIds: new[] { "chrome" }));
    }

    [Fact]
    public void SeveralWithTheSameExecutableName_OnlyTheMovedOneCounts()
    {
        var work = new Browser("chrome", "Work", "/fake/old/chrome.exe", null);
        var chromium = new Browser("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null);

        // The moved one is updated even though its name ("Work") differs.
        Assert.Equal(
            new[] { Updated(work with { ExecutablePath = "/fake/google/chrome.exe" }) },
            Decide(new[] { work, chromium }, new[] { FoundChrome }, goneIds: new[] { "chrome" }));
    }

    [Fact]
    public void SeveralMoved_TheOneWithTheSameNameIsUpdated()
    {
        var chrome = new Browser("chrome", "google chrome", "/fake/old/google/chrome.exe", null); // names ignore case
        var chromium = new Browser("chrome-2", "Chromium", "/fake/old/chromium/chrome.exe", null);

        Assert.Equal(
            new[] { Updated(chrome with { ExecutablePath = "/fake/google/chrome.exe" }) },
            Decide(new[] { chrome, chromium }, new[] { FoundChrome }, goneIds: new[] { "chrome", "chrome-2" }));
    }

    [Fact]
    public void SeveralMoved_NothingSinglesOneOut_NothingChanges()
    {
        var work = new Browser("chrome", "Work", "/fake/a/chrome.exe", null);
        var play = new Browser("chrome-2", "Play", "/fake/b/chrome.exe", null);

        // Not updated, and not added a third time.
        Assert.Empty(Decide(new[] { work, play }, new[] { FoundChrome }, goneIds: new[] { "chrome", "chrome-2" }));
    }

    [Fact]
    public void NewBrowserWhoseNameIsTaken_GetsANumber()
    {
        // Firefox installed twice on Linux: the distribution's package, then Flatpak's.
        // With one name for both, rules naming "Firefox" would stop working.
        var package = new Browser("firefox", "Firefox", "/usr/bin/firefox", null);
        var flatpak = new DetectedBrowser("Firefox", "/var/lib/flatpak/exports/bin/org.mozilla.firefox");

        Assert.Equal(
            new[] { Added("org.mozilla.firefox", "Firefox (2)", flatpak.ExecutablePath) },
            Decide(new[] { package }, new[] { flatpak }, goneIds: None));
    }

    [Fact]
    public void IdStillInTheHistory_IsNotGivenAgain()
    {
        // Chrome was removed, but its choices are still in the history: a newly
        // detected Chrome mustn't take them over (ADR-0027).
        var changes = Decide(Array.Empty<Browser>(), new[] { FoundChrome }, goneIds: None, historyIds: new[] { "chrome" });

        Assert.Equal("chrome-2", Assert.Single(changes).Browser.Id);
    }
}

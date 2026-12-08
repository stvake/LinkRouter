using LinkRouter.Core.Domain.Browsers;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>
/// Tests for the browser id and matching rules.
/// </summary>
public class BrowserIdentityTests
{
    [Theory]
    [InlineData("/fake/dir/chrome.exe", "chrome")]
    [InlineData("/fake/dir/MSEdge.EXE", "msedge")]                     // lowercase, ".exe" dropped whatever its case
    [InlineData("/usr/bin/firefox", "firefox")]                        // no extension (Linux)
    [InlineData("/usr/bin/google-chrome-stable", "google-chrome-stable")]
    [InlineData("/opt/brave.com/brave/brave-browser", "brave-browser")] // dots in folders don't matter
    [InlineData("/var/lib/flatpak/exports/bin/org.torproject.torbrowser-launcher",
                "org.torproject.torbrowser-launcher")]                 // dots in the name are kept (Flatpak)
    [InlineData("/opt/browser/start.sh", "start.sh")]                  // only ".exe" is removed
    public void ExecutableName_IsTheFileName_WithoutExe(string executablePath, string expected)
    {
        Assert.Equal(expected, BrowserIdentity.ExecutableName(executablePath));
    }

    [Theory]
    [InlineData(new string[0], "chrome")]                         // free: the executable name itself
    [InlineData(new[] { "firefox" }, "chrome")]
    [InlineData(new[] { "chrome" }, "chrome-2")]                  // taken: first free suffix
    [InlineData(new[] { "chrome", "chrome-2" }, "chrome-3")]
    [InlineData(new[] { "chrome", "chrome-3" }, "chrome-2")]      // a gap is reused
    public void NewId_IsTheExecutableName_OrTheFirstFreeSuffix(string[] configuredIds, string expected)
    {
        Assert.Equal(expected, BrowserIdentity.NewId("/fake/chromium/chrome.exe", configuredIds, Array.Empty<string>()));
    }

    [Fact]
    public void NewId_AnIdStillInTheHistory_IsTakenToo()
    {
        // Chrome was removed, its choices are still in the history (ADR-0027).
        var id = BrowserIdentity.NewId("/fake/chromium/chrome.exe", configuredIds: new[] { "chrome-2" }, historyIds: new[] { "chrome" });

        Assert.Equal("chrome-3", id);
    }

    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", null);
    private static readonly Browser Chromium = new("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null);
    private static readonly Browser Firefox = new("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null);

    [Fact]
    public void FindMatches_SamePath_IgnoringCase_IsTheMatch()
    {
        var matches = BrowserIdentity.FindMatches(new[] { Chrome, Chromium }, "/FAKE/Chromium/Chrome.exe");

        Assert.Equal(Chromium, matches.SamePath);
        Assert.Empty(matches.SameExecutableName);
    }

    [Fact]
    public void FindMatches_NoSamePath_ListsEveryBrowserWithTheSameExecutableName()
    {
        var matches = BrowserIdentity.FindMatches(new[] { Chrome, Firefox, Chromium }, "/fake/elsewhere/chrome.exe");

        Assert.Null(matches.SamePath);
        Assert.Equal(new[] { Chrome, Chromium }, matches.SameExecutableName);
    }

    [Fact]
    public void FindMatches_UnknownExecutable_MatchesNothing()
    {
        var matches = BrowserIdentity.FindMatches(new[] { Chrome, Firefox }, "/fake/vivaldi/vivaldi.exe");

        Assert.Null(matches.SamePath);
        Assert.Empty(matches.SameExecutableName);
    }

    [Fact]
    public void OtherWithSamePath_AnotherBrowsersProgram_IsThatBrowser()
    {
        Assert.Equal(Chrome, BrowserIdentity.OtherWithSamePath(new[] { Chrome, Firefox }, Chrome.ExecutablePath.ToUpperInvariant(), "firefox"));
    }

    [Fact]
    public void OtherWithSamePath_ItsOwnProgram_OrAnUnknownOne_IsNull()
    {
        Assert.Null(BrowserIdentity.OtherWithSamePath(new[] { Chrome, Firefox }, Chrome.ExecutablePath, "chrome"));
        Assert.Null(BrowserIdentity.OtherWithSamePath(new[] { Chrome, Firefox }, "/fake/vivaldi/vivaldi.exe", "chrome"));
    }

    [Fact]
    public void FindMatches_TwoFlatpakAppsOfOneVendor_DontMatch()
    {
        var firefox = new Browser("org.mozilla.firefox", "Firefox", "/var/lib/flatpak/exports/bin/org.mozilla.firefox", null);

        var matches = BrowserIdentity.FindMatches(new[] { firefox }, "/var/lib/flatpak/exports/bin/org.mozilla.Thunderbird");

        Assert.Null(matches.SamePath);
        Assert.Empty(matches.SameExecutableName);
    }
}

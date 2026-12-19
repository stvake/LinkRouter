using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>
/// Tests the query through fakes.
/// </summary>
public class PreviewManualAddQueryTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", null);
    private static readonly Browser Chromium = new("chrome-2", "Chromium", "/fake/chromium/chrome.exe", null);

    private static PreviewManualAddQuery Query(FakeBrowserAutoDetector detector, params Browser[] configured)
    {
        var browsers = new FakeBrowserRepository();
        browsers.Browsers.AddRange(configured);
        return new PreviewManualAddQuery(browsers, detector);
    }

    [Fact]
    public void NoMatch_KnownBrowser_SuggestsItsKnownName()
    {
        var detector = new FakeBrowserAutoDetector { KnownNamesByPath = { ["/fake/vivaldi/vivaldi.exe"] = "Vivaldi" } };

        var preview = Query(detector).Handle("/fake/vivaldi/vivaldi.exe");

        Assert.Equal("Vivaldi", preview.SuggestedName);
        Assert.Empty(preview.Matches);
    }

    [Fact]
    public void NoMatch_UnknownExecutable_SuggestsTheFileName()
    {
        var preview = Query(new FakeBrowserAutoDetector()).Handle("/fake/thorium/Thorium.exe");

        Assert.Equal("Thorium", preview.SuggestedName); // as written, not lowercased like an id
        Assert.Empty(preview.Matches);
    }

    [Fact]
    public void SamePath_IsTheOnlyMatch_AndItsNameIsSuggested()
    {
        var preview = Query(new FakeBrowserAutoDetector(), Chrome, Chromium).Handle("/fake/chromium/chrome.exe");

        Assert.Equal("Chromium", preview.SuggestedName);
        Assert.Equal(new[] { "chrome-2" }, preview.Matches.Select(m => m.Id));
        Assert.True(preview.IsSamePath); // already configured: can't be added separately
    }

    [Fact]
    public void SameExecutableName_EveryOneIsAMatch()
    {
        var preview = Query(new FakeBrowserAutoDetector(), Chrome, Chromium).Handle("/fake/elsewhere/chrome.exe");

        Assert.Equal(new[] { "chrome", "chrome-2" }, preview.Matches.Select(m => m.Id));
        Assert.Equal("chrome", preview.SuggestedName); // the file name, not a match's name: two browsers mustn't share one
        Assert.False(preview.IsSamePath); // only the file name matches: can be added separately
    }

    [Fact]
    public void SameExecutableName_KnownBrowser_SuggestsItsKnownName()
    {
        var detector = new FakeBrowserAutoDetector { KnownNamesByPath = { ["/fake/google/chrome.exe"] = "Google Chrome" } };

        var preview = Query(detector, Chromium).Handle("/fake/google/chrome.exe");

        Assert.Equal(new[] { "chrome-2" }, preview.Matches.Select(m => m.Id));
        Assert.Equal("Google Chrome", preview.SuggestedName); // not "Chromium"
    }
}

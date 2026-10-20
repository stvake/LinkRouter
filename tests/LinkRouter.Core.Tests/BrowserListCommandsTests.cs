using LinkRouter.Core.Application.UseCases;
using LinkRouter.Core.Domain;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests the settings window's simple list query and remove command through fakes.
/// </summary>
public class BrowserListCommandsTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", "icons/chrome.png");
    private static readonly Browser Firefox = new("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null);

    [Fact]
    public void ListBrowsers_ReturnsEveryBrowserWithItsPath_InConfiguredOrder()
    {
        var browsers = new FakeBrowserRepository { Browsers = { Chrome, Firefox } };

        var result = new ListBrowsersQuery(browsers).Handle();

        Assert.Equal(new[] { "chrome", "firefox" }, result.Select(b => b.Id));
        Assert.Equal("/fake/google/chrome.exe", result[0].ExecutablePath);
        Assert.Equal("icons/chrome.png", result[0].IconPath);
    }

    [Fact]
    public void RemoveBrowser_RemovesOnlyThatBrowser()
    {
        var browsers = new FakeBrowserRepository { Browsers = { Chrome, Firefox } };

        new RemoveBrowserCommand(browsers).Handle("chrome");

        Assert.Equal(new[] { Firefox }, browsers.Browsers);
    }
}

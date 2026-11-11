using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

/// <summary>
/// Tests the settings window's browser list query through fakes.
/// </summary>
public class ListBrowsersQueryTests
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
}

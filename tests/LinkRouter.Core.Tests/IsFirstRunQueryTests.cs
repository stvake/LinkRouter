using LinkRouter.Core.Application.UseCases;
using LinkRouter.Core.Domain;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests the query through fakes.
/// </summary>
public class IsFirstRunQueryTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", null);

    [Fact]
    public void NothingSavedYet_IsTheFirstRun()
    {
        Assert.True(new IsFirstRunQuery(new FakeBrowserRepository()).Handle());
    }

    [Fact]
    public void AfterABrowserWasAdded_IsNotTheFirstRun()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);

        Assert.False(new IsFirstRunQuery(browsers).Handle());
    }

    [Fact]
    public void EveryBrowserRemovedAgain_IsStillNotTheFirstRun()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Add(Chrome);
        browsers.Remove("chrome"); // the list is empty, but it was saved on purpose

        Assert.False(new IsFirstRunQuery(browsers).Handle());
    }
}

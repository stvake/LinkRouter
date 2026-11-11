using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>Starts nothing: returns the outcome the test chose and remembers the last call.</summary>
public sealed class FakeBrowserLauncher : IBrowserLauncher
{
    public bool ShouldSucceed { get; set; } = true;
    public (Browser Browser, string Url)? LastLaunch { get; private set; }

    public bool TryLaunch(Browser browser, string url)
    {
        LastLaunch = (browser, url);
        return ShouldSucceed;
    }
}

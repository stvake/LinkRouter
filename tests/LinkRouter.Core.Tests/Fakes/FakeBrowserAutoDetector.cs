using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>Scans nothing: "finds" exactly the browsers the test put in.</summary>
public sealed class FakeBrowserAutoDetector : IBrowserAutoDetector
{
    public List<Browser> Browsers { get; } = new();

    public IReadOnlyList<Browser> DetectInstalledBrowsers() => Browsers;
}

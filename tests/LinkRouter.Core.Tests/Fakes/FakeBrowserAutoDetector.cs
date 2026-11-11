using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>
/// Scans nothing: "finds" exactly the browsers the test put in, and knows the
/// names the test gave it.
/// </summary>
public sealed class FakeBrowserAutoDetector : IBrowserAutoDetector
{
    public List<DetectedBrowser> Browsers { get; } = new();
    public Dictionary<string, string> KnownNamesByPath { get; } = new();

    public IReadOnlyList<DetectedBrowser> DetectInstalledBrowsers() => Browsers;

    public string? KnownName(string executablePath) => KnownNamesByPath.GetValueOrDefault(executablePath);
}

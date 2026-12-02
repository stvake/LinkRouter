using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>Reports the registration the test sets; changing it isn't used by any test.</summary>
public sealed class FakeLinkHandlerRegistration : ILinkHandlerRegistration
{
    public string? RegisteredExecutablePath { get; set; }

    public bool SetsDefaultDirectly { get; set; }

    public string? GetRegisteredExecutablePath() => RegisteredExecutablePath;

    public bool Register(string executablePath) => throw new NotSupportedException();

    public bool Unregister() => throw new NotSupportedException();

    public bool OpenDefaultAppsSettings() => throw new NotSupportedException();
}

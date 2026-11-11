using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): removes a browser from the configured list. Its history is
/// kept (ADR-0009); the suggestion rule ignores browsers that are no longer
/// configured, and if the same browser is added again it gets a fresh id.
/// </summary>
public sealed class RemoveBrowserCommand
{
    private readonly IBrowserRepository _browsers;

    public RemoveBrowserCommand(IBrowserRepository browsers)
    {
        _browsers = browsers;
    }

    public void Handle(string browserId) => _browsers.Remove(browserId);
}

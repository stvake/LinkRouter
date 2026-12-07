using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): removes a browser from the configured list. Its history is
/// kept (ADR-0009); the suggestion rule ignores browsers that are no longer
/// configured. Its id becomes free again: a browser added later with the same
/// executable name gets that id (BrowserIdentity.NewId), and the kept history
/// counts for it again.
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

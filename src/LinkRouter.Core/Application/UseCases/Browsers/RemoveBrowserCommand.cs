using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): removes a browser from the configured list. Its history is
/// kept (ADR-0009); the suggestion rule ignores browsers that are no longer
/// configured. Its id isn't given to a browser added later while the history
/// still holds it (ADR-0027), so the kept choices never count for another
/// browser, nor for this one if it is added again.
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

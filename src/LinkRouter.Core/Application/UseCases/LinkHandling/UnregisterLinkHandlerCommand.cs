using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.LinkHandling;

/// <summary>
/// Command (CQS): removes the link-handler registration, whichever copy it
/// points to. Returns only whether it worked.
/// </summary>
public sealed class UnregisterLinkHandlerCommand
{
    private readonly ILinkHandlerRegistration _registration;

    public UnregisterLinkHandlerCommand(ILinkHandlerRegistration registration)
    {
        _registration = registration;
    }

    public bool Handle() => _registration.Unregister();
}

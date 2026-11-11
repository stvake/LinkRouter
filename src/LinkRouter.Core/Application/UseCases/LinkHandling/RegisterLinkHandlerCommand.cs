using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.LinkHandling;

/// <summary>
/// Command (CQS): registers the running executable as the link handler,
/// replacing a registration for another copy. Returns only whether it worked.
/// </summary>
public sealed class RegisterLinkHandlerCommand
{
    private readonly ILinkHandlerRegistration _registration;
    private readonly string _currentExecutablePath;

    public RegisterLinkHandlerCommand(ILinkHandlerRegistration registration, string currentExecutablePath)
    {
        _registration = registration;
        _currentExecutablePath = currentExecutablePath;
    }

    public bool Handle() => _registration.Register(_currentExecutablePath);
}

using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.LinkHandling;

/// <summary>
/// Command (CQS): opens the OS settings where the user chooses the default app
/// for links. It changes no data, but it acts outside the app, so it is not a
/// query. Returns only whether it worked.
/// </summary>
public sealed class OpenDefaultAppsSettingsCommand
{
    private readonly ILinkHandlerRegistration _registration;

    public OpenDefaultAppsSettingsCommand(ILinkHandlerRegistration registration)
    {
        _registration = registration;
    }

    public bool Handle() => _registration.OpenDefaultAppsSettings();
}

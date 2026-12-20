using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.LinkHandling;

/// <summary>
/// Command (CQS): opens the OS settings where the user chooses the default app
/// for links, on an OS where that is the user's choice
/// (<see cref="IDefaultAppsSettings"/>). It changes no data, but it acts outside
/// the app, so it is not a query. Returns only whether it worked.
/// </summary>
public sealed class OpenDefaultAppsSettingsCommand
{
    private readonly IDefaultAppsSettings _settings;

    public OpenDefaultAppsSettingsCommand(IDefaultAppsSettings settings)
    {
        _settings = settings;
    }

    public bool Handle() => _settings.Open();
}

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// The OS settings where the user chooses the default app for links. Only an OS
/// that doesn't let an app make itself the default has an adapter (Windows);
/// elsewhere, registering is enough (ADR-0035).
/// </summary>
public interface IDefaultAppsSettings
{
    /// <summary>Opens the settings. The app must be registered, or they don't offer it.</summary>
    /// <returns>False if they couldn't be opened.</returns>
    bool Open();
}

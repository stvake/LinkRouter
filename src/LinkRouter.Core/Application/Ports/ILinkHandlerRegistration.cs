namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Registers the app with the OS as a handler for http/https links, so the
/// user can make it the default app for links (ADR-0020). Implemented per OS;
/// only Windows has an adapter so far.
/// </summary>
public interface ILinkHandlerRegistration
{
    /// <returns>
    /// The executable the registration points to, or null if the app isn't
    /// registered.
    /// </returns>
    string? GetRegisteredExecutablePath();

    /// <summary>
    /// Registers the given executable, replacing any earlier registration
    /// (there is one per user).
    /// </summary>
    /// <returns>False if the registration couldn't be written.</returns>
    bool Register(string executablePath);

    /// <summary>Removes the registration; also succeeds if there was none.</summary>
    /// <returns>False if it couldn't be removed.</returns>
    bool Unregister();

    /// <summary>
    /// Opens the OS settings where the user chooses the default app for links;
    /// the app can't make itself the default.
    /// </summary>
    /// <returns>False if the settings couldn't be opened.</returns>
    bool OpenDefaultAppsSettings();
}

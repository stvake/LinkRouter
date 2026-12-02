namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Registers the app with the OS as a handler for http/https links, so the
/// app becomes the default app for links: on Windows the user chooses it in
/// the OS settings (ADR-0020); on Linux registering makes it the default
/// (ADR-0024). Implemented per OS.
/// </summary>
public interface ILinkHandlerRegistration
{
    /// <summary>
    /// True if <see cref="Register"/> also makes the app the default for links
    /// (Linux); false if the user chooses it in the OS settings, which
    /// <see cref="OpenDefaultAppsSettings"/> opens (Windows).
    /// </summary>
    bool SetsDefaultDirectly { get; }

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
    /// Opens the OS settings where the user chooses the default app for links.
    /// Only offered when the app can't make itself the default
    /// (<see cref="SetsDefaultDirectly"/> is false).
    /// </summary>
    /// <returns>False if the settings couldn't be opened, or the OS has no such page to open.</returns>
    bool OpenDefaultAppsSettings();
}

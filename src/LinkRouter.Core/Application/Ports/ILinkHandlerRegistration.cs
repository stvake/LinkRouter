namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Registers the app with the OS as a handler for http/https links. Where the
/// OS lets an app become the default by itself, registering does that too
/// (Linux, ADR-0024); where it doesn't, the user then chooses the app in the OS
/// settings (Windows, ADR-0020; <see cref="IDefaultAppsSettings"/>).
/// Implemented per OS.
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
}

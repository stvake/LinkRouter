namespace LinkRouter.Core.Application.Dtos;

/// <summary>Whether links are registered to the app, and to which copy of it.</summary>
public enum LinkHandlerState
{
    NotRegistered,
    ThisCopy,  // registered for the running executable
    OtherCopy  // registered for another executable (the app moved, or a second copy)
}

/// <summary>
/// The link-handler registration as the settings window shows it. No behaviour, only data.
/// </summary>
public sealed record LinkHandlerStatusDto(
    LinkHandlerState State,
    string? RegisteredExecutablePath, // null when not registered
    bool SetsDefaultDirectly // registering also makes the app the default (Linux); otherwise the user chooses it in the OS settings (Windows)
);

namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// A configured browser as the settings window shows it: unlike
/// <see cref="BrowserDto"/>, with its executable path, and without a suggestion.
/// No behaviour, only data.
/// </summary>
public sealed record ConfiguredBrowserDto(
    string Id,
    string Name,
    string ExecutablePath,
    string? IconPath
);

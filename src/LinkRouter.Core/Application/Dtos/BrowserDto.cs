namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// A browser as the popup shows it: no executable path, plus whether it should
/// be pre-selected. No behaviour, only data.
/// </summary>
public sealed record BrowserDto(
    string Id,
    string Name,
    string? IconPath,
    bool IsSuggested // true => pre-select this browser in the popup
);

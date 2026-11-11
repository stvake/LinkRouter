namespace LinkRouter.Core.Domain.Browsers;

/// <summary>
/// A browser the user has configured (auto-detected or added manually).
/// Identity is <see cref="Id"/>, not the executable path: a path can go stale
/// (browser moved or uninstalled), the Id doesn't.
/// </summary>
public sealed record Browser(
    string Id,
    string Name,
    string ExecutablePath,
    string? IconPath // null => the UI shows the browser's name as text instead
);

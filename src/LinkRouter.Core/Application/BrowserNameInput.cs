using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application;

/// <summary>
/// Checks a browser name typed in a dialog by Core's rules for names
/// (<see cref="BrowserName"/>), so both dialogs use the same rules without
/// knowing them. Like <see cref="LinkParser"/>: pure, static input
/// checking at the boundary.
/// </summary>
public static class BrowserNameInput
{
    /// <returns>True if the name can be saved as it is: not blank, and without <c>"</c>.</returns>
    public static bool IsValid(string name) => BrowserName.IsValid(name);

    /// <returns>True if another browser has this name (ignoring case), so rules couldn't name either of them.</returns>
    public static bool IsTaken(string name, IEnumerable<string> otherNames) => BrowserName.IsTaken(name, otherNames);
}

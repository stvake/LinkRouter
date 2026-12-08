using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application;

/// <summary>
/// Checks a browser name typed in a dialog by the rule Core applies when it
/// saves one (<see cref="BrowserName"/>), so both dialogs use the same rule
/// without knowing it. Like <see cref="LinkParser"/>: pure, static input
/// checking at the boundary.
/// </summary>
public static class BrowserNameInput
{
    /// <returns>True if the name can be saved as it is: not blank, and without <c>"</c>.</returns>
    public static bool IsValid(string name) => BrowserName.IsValid(name);
}

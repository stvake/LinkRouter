namespace LinkRouter.Core.Domain.Browsers;

/// <summary>
/// The display name a browser is saved under. Rules write browser names in
/// double quotes (ADR-0021), so a name can't contain <c>"</c>: the dialogs
/// don't accept one, and this removes any that still gets through.
/// Pure: no file system access.
/// </summary>
public static class BrowserName
{
    /// <returns>
    /// The name without <c>"</c> and surrounding spaces; if nothing is left,
    /// the executable's file name.
    /// </returns>
    public static string Clean(string name, string executablePath)
    {
        var cleaned = name.Replace("\"", "").Trim();
        return cleaned.Length > 0 ? cleaned : Path.GetFileNameWithoutExtension(executablePath);
    }
}

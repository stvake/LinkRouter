namespace LinkRouter.Core.Domain.Browsers;

/// <summary>
/// The display name a browser is saved under. Rules write browser names in
/// double quotes (ADR-0021), so a name can't contain <c>"</c>: the dialogs
/// accept only a <see cref="IsValid"/> name, and <see cref="Clean"/> removes
/// any <c>"</c> that still gets through.
/// Pure: no file system access.
/// </summary>
public static class BrowserName
{
    /// <returns>True if the name can be saved as it is: not blank, and without <c>"</c>.</returns>
    public static bool IsValid(string name) => !string.IsNullOrWhiteSpace(name) && !name.Contains('"');

    /// <returns>True if the two names count as one, as rules compare them: ignoring case (ADR-0021).</returns>
    public static bool AreSame(string name, string otherName) =>
        string.Equals(name, otherName, StringComparison.OrdinalIgnoreCase);

    /// <returns>
    /// True if another browser has this name, ignoring case and surrounding
    /// spaces. Rules can't name browsers that share a name: such a rule is
    /// skipped (ADR-0021).
    /// </returns>
    public static bool IsTaken(string name, IEnumerable<string> otherNames) =>
        otherNames.Any(other => AreSame(other, name.Trim()));

    /// <summary>
    /// A name no other browser has: the name itself, or, if it is taken, the
    /// name with the first free number (<c>Firefox (2)</c>, <c>Firefox (3)</c>…).
    /// For detected browsers, whose names no one confirms.
    /// </summary>
    public static string Unique(string name, IReadOnlyCollection<string> otherNames)
    {
        if (!IsTaken(name, otherNames))
            return name;

        for (var number = 2; ; number++)
        {
            var numbered = $"{name} ({number})";
            if (!IsTaken(numbered, otherNames))
                return numbered;
        }
    }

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

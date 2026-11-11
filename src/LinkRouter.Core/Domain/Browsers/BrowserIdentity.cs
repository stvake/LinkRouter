namespace LinkRouter.Core.Domain.Browsers;

/// <summary>
/// How browsers are identified (ADR-0017). Two separate questions:
/// <list type="bullet">
///   <item>
///     <b>Id:</b> created once, when a browser is first added, and never changed,
///     since the history points to it. It is the executable's file name, with a
///     suffix if that is already taken (<c>chrome</c>, then <c>chrome-2</c>).
///   </item>
///   <item>
///     <b>Matching:</b> whether an executable belongs to a browser that is
///     already configured: first by the same full path, otherwise by the same
///     executable file name (the browser may have moved).
///   </item>
/// </list>
/// Pure: no file system access.
/// </summary>
public static class BrowserIdentity
{
    /// <summary>The executable's file name, lowercase, without the extension (<c>…\MSEdge.exe</c> → <c>msedge</c>).</summary>
    public static string ExecutableName(string executablePath) =>
        Path.GetFileNameWithoutExtension(executablePath).ToLowerInvariant();

    /// <summary>
    /// An id for a new browser: its executable name, or, if that is taken,
    /// the executable name with the first free suffix (<c>chrome-2</c>, <c>chrome-3</c>…).
    /// </summary>
    public static string NewId(string executablePath, IEnumerable<string> takenIds)
    {
        var taken = takenIds.ToHashSet();
        var baseId = ExecutableName(executablePath);
        if (!taken.Contains(baseId))
            return baseId;

        for (var suffix = 2; ; suffix++)
        {
            var id = $"{baseId}-{suffix}";
            if (!taken.Contains(id))
                return id;
        }
    }

    /// <summary>
    /// Finds the configured browsers this executable may belong to.
    /// Paths are compared ignoring case.
    /// </summary>
    /// <returns>
    /// The browser with the same path, if there is one (then the other list is
    /// empty); otherwise every browser whose executable has the same file name.
    /// </returns>
    public static BrowserMatches FindMatches(IEnumerable<Browser> configured, string executablePath)
    {
        var browsers = configured.ToList();

        var samePath = browsers.FirstOrDefault(b =>
            string.Equals(b.ExecutablePath, executablePath, StringComparison.OrdinalIgnoreCase));
        if (samePath is not null)
            return new BrowserMatches(samePath, Array.Empty<Browser>());

        var executableName = ExecutableName(executablePath);
        return new BrowserMatches(
            SamePath: null,
            SameExecutableName: browsers.Where(b => ExecutableName(b.ExecutablePath) == executableName).ToList());
    }
}

/// <summary>Result of <see cref="BrowserIdentity.FindMatches"/>.</summary>
public sealed record BrowserMatches(Browser? SamePath, IReadOnlyList<Browser> SameExecutableName);

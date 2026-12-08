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
    /// <summary>
    /// The executable's file name, lowercase, without a Windows <c>.exe</c>
    /// (<c>…\MSEdge.exe</c> → <c>msedge</c>). Nothing else is removed: Linux
    /// programs have no extension, and their names may contain dots, like
    /// Flatpak's <c>org.torproject.torbrowser-launcher</c> (ADR-0022).
    /// </summary>
    public static string ExecutableName(string executablePath)
    {
        var name = Path.GetFileName(executablePath).ToLowerInvariant();
        return name.EndsWith(".exe") ? name[..^".exe".Length] : name;
    }

    /// <summary>
    /// An id for a new browser: its executable name, or, if that is taken,
    /// the executable name with the first free suffix (<c>chrome-2</c>, <c>chrome-3</c>…).
    /// An id is taken if a configured browser has it, or if the history still
    /// holds it: a removed browser's choices must not count for a new browser
    /// that would get its id (ADR-0027).
    /// </summary>
    /// <param name="configuredIds">The ids of the configured browsers.</param>
    /// <param name="historyIds">The browser ids the history still holds.</param>
    public static string NewId(string executablePath, IEnumerable<string> configuredIds, IEnumerable<string> historyIds)
    {
        var taken = configuredIds.Concat(historyIds).ToHashSet();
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

    /// <summary>
    /// The configured browser, other than <paramref name="browserId"/>, that
    /// already has this executable (the same path, ignoring case), or null.
    /// Such an executable can't be given to <paramref name="browserId"/>: the
    /// same executable is never configured twice.
    /// </summary>
    public static Browser? OtherWithSamePath(IEnumerable<Browser> configured, string executablePath, string browserId) =>
        FindMatches(configured, executablePath).SamePath is { } samePath && samePath.Id != browserId
            ? samePath
            : null;
}

/// <summary>Result of <see cref="BrowserIdentity.FindMatches"/>.</summary>
public sealed record BrowserMatches(Browser? SamePath, IReadOnlyList<Browser> SameExecutableName);

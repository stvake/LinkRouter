namespace LinkRouter.App;

/// <summary>
/// Where the app's files are: everything lives next to the executable
/// (ADR-0012). Read by the composition root, which gives the folders to the
/// adapters, and by the icon converter, which resolves icon paths relative to
/// the data folder.
/// </summary>
internal static class AppPaths
{
    /// <summary>The data folder: browsers, history, exclude list, rules and icons.</summary>
    public static string DataDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "data");

    /// <summary>The app's icon as a PNG, copied next to the program by the build (for Linux's desktop entry).</summary>
    public static string AppIconPng { get; } = Path.Combine(AppContext.BaseDirectory, "Assets", "link-router.png");
}

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Where Linux applications keep their shared data, such as desktop entries
/// (<see cref="DesktopEntry"/>) and icons (<see cref="IconTheme"/>):
/// freedesktop.org XDG Base Directory Specification.
/// </summary>
internal static class XdgDirectories
{
    /// <summary>The user's own data folder: XDG_DATA_HOME, by default ~/.local/share.</summary>
    public static string DataHome
    {
        get
        {
            var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            return string.IsNullOrEmpty(dataHome)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share")
                : dataHome;
        }
    }

    /// <summary>
    /// Every data folder, in order of priority: <see cref="DataHome"/>, then
    /// those in XDG_DATA_DIRS, by default /usr/local/share:/usr/share.
    /// </summary>
    public static IEnumerable<string> DataDirectories()
    {
        yield return DataHome;

        var dataDirs = Environment.GetEnvironmentVariable("XDG_DATA_DIRS");
        if (string.IsNullOrEmpty(dataDirs))
            dataDirs = "/usr/local/share:/usr/share";

        foreach (var directory in dataDirs.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Path.IsPathRooted(directory)) // relative entries are invalid in these variables
                yield return directory;
        }
    }
}

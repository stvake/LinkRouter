using System.Text;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// One desktop entry: a <c>.desktop</c> file, the standard way an installed
/// application presents itself to Linux desktops (freedesktop.org Desktop Entry
/// Specification), whatever installed it (the distribution's packages,
/// Flatpak, Snap). Only the <c>[Desktop Entry]</c> group is read:
/// <c>[Desktop Action …]</c> groups ("New Window", "New Private Window") have
/// their own Exec lines. Only the keys Link Router needs.
/// </summary>
/// <param name="FilePath">The .desktop file.</param>
/// <param name="Icon">The <c>Icon=</c> value: an icon name (looked up in the icon theme) or an absolute path.</param>
/// <param name="Categories">The <c>Categories=</c> list, e.g. Network, WebBrowser.</param>
/// <param name="Hidden"><c>Hidden=true</c>: the entry counts as deleted.</param>
internal sealed record DesktopEntry(
    string FilePath,
    string? Name,
    string? Exec,
    string? TryExec,
    string? Icon,
    IReadOnlyList<string> Categories,
    bool Hidden)
{
    /// <summary>
    /// Every desktop entry visible to this user, in the specification's order
    /// of priority: the folder in XDG_DATA_HOME first, then each folder in
    /// XDG_DATA_DIRS. An entry hides a later one with the same id (its file
    /// name), which is how a user's own entry overrides a system one; a hidden
    /// entry is included, so that it still hides the later ones. Files and
    /// folders that can't be read are skipped.
    /// </summary>
    public static IReadOnlyList<DesktopEntry> ReadAll() => ReadFrom(DataDirectories());

    /// <summary><see cref="ReadAll"/> for the given data folders, the first having priority.</summary>
    internal static IReadOnlyList<DesktopEntry> ReadFrom(IEnumerable<string> dataDirectories)
    {
        var entries = new List<DesktopEntry>();
        var seenIds = new HashSet<string>();

        foreach (var dataDirectory in dataDirectories)
        {
            var applications = Path.Combine(dataDirectory, "applications");
            if (!Directory.Exists(applications))
                continue;

            string[] files;
            try
            {
                files = Directory.GetFiles(applications, "*.desktop", SearchOption.AllDirectories);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                continue;
            }
            Array.Sort(files, StringComparer.Ordinal); // the same order on every run

            foreach (var file in files)
            {
                // The id: the path inside applications/, with "/" turned into "-".
                var id = Path.GetRelativePath(applications, file).Replace('/', '-');
                if (!seenIds.Add(id))
                    continue;

                if (TryRead(file) is { } entry)
                    entries.Add(entry);
            }
        }

        return entries;
    }

    /// <summary>
    /// XDG_DATA_HOME (default ~/.local/share), then XDG_DATA_DIRS (default
    /// /usr/local/share:/usr/share). Also where the icon themes are (<see cref="IconTheme"/>).
    /// </summary>
    internal static IEnumerable<string> DataDirectories()
    {
        var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        yield return string.IsNullOrEmpty(dataHome)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share")
            : dataHome;

        var dataDirs = Environment.GetEnvironmentVariable("XDG_DATA_DIRS");
        if (string.IsNullOrEmpty(dataDirs))
            dataDirs = "/usr/local/share:/usr/share";

        foreach (var directory in dataDirs.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Path.IsPathRooted(directory)) // relative entries are invalid in these variables
                yield return directory;
        }
    }

    private static DesktopEntry? TryRead(string file)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        var values = new Dictionary<string, string>();
        var inMainGroup = false;
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            if (line.StartsWith('['))
            {
                inMainGroup = line == "[Desktop Entry]";
                continue;
            }

            var equals = line.IndexOf('=');
            if (!inMainGroup || equals <= 0)
                continue;

            // Translations ("Name[de]=…") are different keys, so they don't replace
            // the plain "Name"; if a key repeats, the first value wins.
            values.TryAdd(line[..equals].Trim(), Unescape(line[(equals + 1)..].Trim()));
        }

        if (values.Count == 0)
            return null; // no [Desktop Entry] group: not a desktop entry

        return new DesktopEntry(
            file,
            values.GetValueOrDefault("Name"),
            values.GetValueOrDefault("Exec"),
            values.GetValueOrDefault("TryExec"),
            values.GetValueOrDefault("Icon"),
            values.GetValueOrDefault("Categories", "").Split(';', StringSplitOptions.RemoveEmptyEntries),
            values.GetValueOrDefault("Hidden") == "true");
    }

    /// <summary>The specification's escapes in values: \s, \n, \t, \r and \\.</summary>
    private static string Unescape(string value)
    {
        if (!value.Contains('\\'))
            return value;

        var result = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '\\' || i + 1 >= value.Length)
            {
                result.Append(value[i]);
                continue;
            }

            i++;
            result.Append(value[i] switch
            {
                's' => ' ',
                'n' => '\n',
                't' => '\t',
                'r' => '\r',
                _ => value[i], // "\\" → "\"; an unknown escape keeps its character
            });
        }
        return result.ToString();
    }
}

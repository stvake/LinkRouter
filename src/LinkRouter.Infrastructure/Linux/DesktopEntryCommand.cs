using System.Text;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Reads a desktop entry's <c>Exec=</c> line (Desktop Entry Specification,
/// "The Exec key") as a command that opens a URL: one program, given the URL,
/// and nothing else, which is all the launcher can run.
/// </summary>
internal static class DesktopEntryCommand
{
    /// <returns>
    /// The program that opens a URL given as its only argument, or null if the
    /// command is anything else: an extra argument means another tool or mode
    /// (e.g. <c>--settings</c>, or <c>exo-open --launch WebBrowser</c>).
    /// </returns>
    public static string? UrlProgram(DesktopEntry entry)
    {
        if (entry.Exec is null || SplitArguments(entry.Exec) is not { } allWords)
            return null;

        // Placeholders for the URL or files (%u, %U, %f, …), and Flatpak's
        // file-forwarding markers around them: the URL is passed by the launcher.
        var words = allWords
            .Where(w => !IsFieldCode(w) && w is not ("@@" or "@@u" or "@@f"))
            .ToList();

        // "env VAR=value … program …": Snap entries set variables this way.
        if (words.Count > 0 && words[0] == "env")
            words = words.Skip(1).SkipWhile(w => w.Contains('=')).ToList();

        if (words.Count == 0)
            return null;

        if (Path.GetFileName(words[0]) == "flatpak")
            return FlatpakProgram(entry, words);

        return words.Count == 1 ? FindProgram(words[0]) : null;
    }

    /// <summary>
    /// An absolute path, if the file exists; a bare name is looked up in PATH,
    /// as a shell would (<c>firefox</c> → <c>/usr/bin/firefox</c>). Links are
    /// not followed: the path in PATH is the intended way to start the program.
    /// </summary>
    /// <returns>The program's path, or null if it isn't found.</returns>
    public static string? FindProgram(string program)
    {
        if (Path.IsPathRooted(program))
            return File.Exists(program) ? program : null;
        if (program.Contains('/'))
            return null; // relative paths aren't allowed in desktop entries

        var directories = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(':', StringSplitOptions.RemoveEmptyEntries);
        foreach (var directory in directories)
        {
            var candidate = Path.Combine(directory, program);
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    /// <summary>
    /// <c>flatpak run [options] &lt;app-id&gt;</c>: Flatpak exports a runnable
    /// script per app next to the entries it exports
    /// (<c>&lt;root&gt;/exports/share/applications/</c> → <c>&lt;root&gt;/exports/bin/&lt;app-id&gt;</c>).
    /// It passes its arguments on, so it is launched like any program.
    /// </summary>
    /// <returns>The script, or null if the command has more than the app id, or the script isn't there.</returns>
    private static string? FlatpakProgram(DesktopEntry entry, List<string> words)
    {
        if (words.Count < 3 || words[1] != "run")
            return null;

        // After "run": options (--branch=…, --arch=…, --command=…, --file-forwarding), then the app id.
        var rest = words.Skip(2).SkipWhile(w => w.StartsWith('-')).ToList();
        if (rest.Count != 1)
            return null; // no app id, or more arguments after it (another mode)

        var applications = Path.GetDirectoryName(entry.FilePath);
        if (applications is null)
            return null;

        var exports = Path.GetFullPath(Path.Combine(applications, "..", ".."));
        var script = Path.Combine(exports, "bin", rest[0]);
        return File.Exists(script) ? script : null;
    }

    /// <summary>%f %F %u %U %i %c %k, and the deprecated %d %D %n %N %v %m.</summary>
    private static bool IsFieldCode(string word) =>
        word.Length == 2 && word[0] == '%' && "fFuUickdDnNvm".Contains(word[1]);

    /// <summary>
    /// Splits the command into words at spaces; a word may be in double quotes,
    /// where a backslash makes the next character literal.
    /// </summary>
    /// <returns>The words, or null if a quote isn't closed.</returns>
    private static List<string>? SplitArguments(string exec)
    {
        var words = new List<string>();
        var current = new StringBuilder();
        var inWord = false;
        var inQuotes = false;

        for (var i = 0; i < exec.Length; i++)
        {
            var c = exec[i];
            if (inQuotes)
            {
                if (c == '\\' && i + 1 < exec.Length)
                    current.Append(exec[++i]);
                else if (c == '"')
                    inQuotes = false;
                else
                    current.Append(c);
            }
            else if (c == '"')
            {
                inQuotes = true;
                inWord = true;
            }
            else if (c is ' ' or '\t')
            {
                if (inWord)
                {
                    words.Add(current.ToString());
                    current.Clear();
                    inWord = false;
                }
            }
            else
            {
                current.Append(c);
                inWord = true;
            }
        }

        if (inQuotes)
            return null;
        if (inWord)
            words.Add(current.ToString());
        return words;
    }
}

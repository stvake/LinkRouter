using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Infrastructure.Storage;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Adapter for <see cref="ILinkHandlerRegistration"/> on Linux (ADR-0024),
/// for the current user only:
/// <list type="bullet">
/// <item>a desktop entry, <c>link-router.desktop</c>, in the user's
/// applications folder: it runs <c>"&lt;exe&gt;" %u</c> (the only place the
/// executable's path is stored), declares http and https links, and is kept
/// out of the application menu. It also keeps the browser that was the
/// default before registering, in its own key (<c>X-LinkRouter-PreviousDefault</c>).</item>
/// <item>the default app for http and https links, set with <c>xdg-mime</c>.
/// Not <c>xdg-settings set default-web-browser</c>: on many desktops that also
/// takes local .html files, which Link Router can't open.</item>
/// </list>
/// Unregistering gives links back to the previous default, then deletes the entry.
/// If registering can't make the app the default, the entry is put back as it
/// was, so the status never shows a registration that doesn't receive links.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class LinuxLinkHandlerRegistration : ILinkHandlerRegistration
{
    private const string EntryId = "link-router.desktop";
    private const string PreviousDefaultKey = "X-LinkRouter-PreviousDefault";
    private static readonly string[] LinkTypes = { "x-scheme-handler/http", "x-scheme-handler/https" };

    private readonly string _iconPath;

    /// <param name="iconPath">The app's icon as a PNG file, named in the entry.</param>
    public LinuxLinkHandlerRegistration(string iconPath)
    {
        _iconPath = iconPath;
    }

    /// <summary>Linux lets an app become the default: registering does it.</summary>
    public bool SetsDefaultDirectly => true;

    // The user's own applications folder: XDG_DATA_HOME, the first of the data folders.
    private static string ApplicationsDirectory => Path.Combine(DesktopEntry.DataDirectories().First(), "applications");

    private static string EntryPath => Path.Combine(ApplicationsDirectory, EntryId);

    public string? GetRegisteredExecutablePath()
    {
        // The entry is written by Register: Exec="<exe>" %u.
        var exec = ReadKey("Exec");
        if (exec is null || !exec.StartsWith('"'))
            return null;

        var closingQuote = exec.IndexOf('"', 1);
        return closingQuote > 1 ? exec[1..closingQuote] : null;
    }

    public bool Register(string executablePath)
    {
        // These would need escaping inside the quoted Exec= path ("%" starts a
        // placeholder like %u); an unusual
        // folder name is better refused than written wrongly.
        if (executablePath.IndexOfAny(new[] { '"', '`', '$', '\\', '%', '\n', '\r' }) >= 0)
            return false;

        string? entryBefore; // the entry as it was, to put back if this fails; null = there was none
        try
        {
            entryBefore = File.Exists(EntryPath) ? File.ReadAllText(EntryPath) : null;

            // The default from before the first registration: registering again
            // (e.g. after a move) finds our own entry as the default, so the
            // value already stored is kept.
            var previousDefault = ReadKey(PreviousDefaultKey) ?? CurrentDefault();
            if (previousDefault == EntryId)
                previousDefault = null;

            var lines = new List<string>
            {
                "[Desktop Entry]",
                "Type=Application",
                "Name=Link Router",
                "Comment=Choose a browser for each link",
                $"Exec=\"{executablePath}\" %u",
                "MimeType=x-scheme-handler/http;x-scheme-handler/https;",
                "NoDisplay=true", // a link handler, not something to start from the menu
                "Terminal=false",
            };
            if (File.Exists(_iconPath))
                lines.Add($"Icon={_iconPath}");
            if (previousDefault is not null)
                lines.Add($"{PreviousDefaultKey}={previousDefault}");

            Directory.CreateDirectory(ApplicationsDirectory);
            SafeFile.WriteAllTextAtomically(EntryPath, string.Join("\n", lines) + "\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        RefreshDesktopDatabase();
        if (Run("xdg-mime", new[] { "default", EntryId }.Concat(LinkTypes)) is not null)
            return true;

        // Not made the default (e.g. xdg-mime is missing). Without this, the new
        // entry would stay, and the status would read "registered" next to the
        // "couldn't register" warning.
        RestoreEntry(entryBefore);
        RefreshDesktopDatabase();
        return false;
    }

    /// <summary>
    /// Puts our entry back as it was before a failed registration: the earlier
    /// entry (registering again, e.g. after a move, keeps the registration that
    /// worked), or none.
    /// </summary>
    private static void RestoreEntry(string? entryBefore)
    {
        try
        {
            if (entryBefore is null)
                File.Delete(EntryPath); // no error if it isn't there
            else
                SafeFile.WriteAllTextAtomically(EntryPath, entryBefore);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Left as written; the status may then show this copy as registered.
        }
    }

    public bool Unregister()
    {
        // Links back to the browser that was the default before, unless the
        // user has already chosen another one since.
        var previousDefault = ReadKey(PreviousDefaultKey);
        if (previousDefault is not null && CurrentDefault() == EntryId
            && Run("xdg-mime", new[] { "default", previousDefault }.Concat(LinkTypes)) is null)
            return false; // still registered, so links still work

        try
        {
            if (File.Exists(EntryPath))
                File.Delete(EntryPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        RefreshDesktopDatabase();
        return true;
    }

    /// <summary>Not offered on Linux: <see cref="SetsDefaultDirectly"/>, and desktops have no common settings page to open.</summary>
    public bool OpenDefaultAppsSettings() => false;

    /// <returns>The desktop entry that opens https links now (e.g. <c>firefox.desktop</c>), or null if none or unknown.</returns>
    private static string? CurrentDefault()
    {
        var output = Run("xdg-mime", new[] { "query", "default", "x-scheme-handler/https" });
        return string.IsNullOrEmpty(output) ? null : output;
    }

    /// <returns>A key's value from our own entry, or null if the entry or the key is missing.</returns>
    private static string? ReadKey(string key)
    {
        try
        {
            if (!File.Exists(EntryPath))
                return null;

            return File.ReadLines(EntryPath)
                .Where(line => line.StartsWith(key + "="))
                .Select(line => line[(key.Length + 1)..].Trim())
                .FirstOrDefault();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Updates the desktop's cache of which entry opens what. Optional: not
    /// every system has the tool, and the defaults work without it.
    /// </summary>
    private static void RefreshDesktopDatabase() =>
        Run("update-desktop-database", new[] { ApplicationsDirectory });

    /// <summary>
    /// Runs a program and waits for it. The arguments are passed one by one
    /// (ArgumentList), so no shell interprets them.
    /// </summary>
    /// <returns>Its output, trimmed; null if it couldn't be started or failed (exit code not 0).</returns>
    private static string? Run(string program, IEnumerable<string> arguments)
    {
        var startInfo = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
        };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
                return null;

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 ? output.Trim() : null;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return null; // e.g. the program isn't installed
        }
    }
}

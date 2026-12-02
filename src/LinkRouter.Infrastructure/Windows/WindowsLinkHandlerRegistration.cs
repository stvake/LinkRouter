using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;
using LinkRouter.Core.Application.Ports;
using Microsoft.Win32;

namespace LinkRouter.Infrastructure.Windows;

/// <summary>
/// Adapter for <see cref="ILinkHandlerRegistration"/> on Windows (ADR-0020).
/// Everything is written under HKEY_CURRENT_USER: for this user only, no admin
/// rights needed.
/// <list type="bullet">
/// <item><c>Software\Classes\LinkRouter.Url</c>, the ProgId: how to open a
/// link. Its <c>shell\open\command</c> is <c>"&lt;exe&gt;" "%1"</c>, the only
/// place that stores the executable's path; <c>DefaultIcon</c> is its icon.</item>
/// <item><c>Software\LinkRouter\Capabilities</c>: the name and description
/// Windows shows, and <c>URLAssociations</c>: http and https are opened with
/// that ProgId.</item>
/// <item><c>Software\RegisteredApplications</c>, value "Link Router": points
/// to the capabilities. Windows' default-apps settings list only the apps
/// found here.</item>
/// </list>
/// Windows doesn't let an app make itself the default (the user's choice is
/// protected), so the user picks it in the settings this adapter opens.
/// Nothing is written under <c>Software\Clients\StartMenuInternet</c>: that
/// would make the app a browser, for Windows and for browser detection.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsLinkHandlerRegistration : ILinkHandlerRegistration
{
    // The name Windows shows; also the RegisteredApplications value that the settings link names.
    private const string AppName = "Link Router";
    private const string ProgId = "LinkRouter.Url";
    private const string ProgIdKey = @"Software\Classes\" + ProgId;
    private const string CommandKey = ProgIdKey + @"\shell\open\command";
    private const string AppKey = @"Software\LinkRouter";
    private const string CapabilitiesKey = AppKey + @"\Capabilities";
    private const string RegisteredApplicationsKey = @"Software\RegisteredApplications";

    /// <summary>Windows doesn't let an app make itself the default: the user chooses it in Settings.</summary>
    public bool SetsDefaultDirectly => false;

    public string? GetRegisteredExecutablePath()
    {
        if (!IsListedInRegisteredApplications())
            return null;

        using var command = Registry.CurrentUser.OpenSubKey(CommandKey);
        return ExecutableFromCommand(command?.GetValue(null) as string);
    }

    public bool Register(string executablePath)
    {
        try
        {
            using (var progId = Registry.CurrentUser.CreateSubKey(ProgIdKey))
            {
                progId.SetValue(null, "Link Router URL"); // null = the key's default value
                progId.SetValue("URL Protocol", "");       // browsers set it on their ProgIds too; harmless
            }

            using (var icon = Registry.CurrentUser.CreateSubKey(ProgIdKey + @"\DefaultIcon"))
                icon.SetValue(null, executablePath + ",0");

            // %1 is replaced by the link. Both are quoted, so a path with spaces
            // or a link with "&" in it stays a single argument.
            using (var command = Registry.CurrentUser.CreateSubKey(CommandKey))
                command.SetValue(null, $"\"{executablePath}\" \"%1\"");

            using (var capabilities = Registry.CurrentUser.CreateSubKey(CapabilitiesKey))
            {
                capabilities.SetValue("ApplicationName", AppName);
                capabilities.SetValue("ApplicationDescription", "Choose a browser for each link.");
                capabilities.SetValue("ApplicationIcon", executablePath + ",0");
            }

            using (var urls = Registry.CurrentUser.CreateSubKey(CapabilitiesKey + @"\URLAssociations"))
            {
                urls.SetValue("http", ProgId);
                urls.SetValue("https", ProgId);
            }

            // Last: Windows offers the app only once this value exists, so if
            // anything above failed, nothing half-written is offered.
            using (var apps = Registry.CurrentUser.CreateSubKey(RegisteredApplicationsKey))
                apps.SetValue(AppName, CapabilitiesKey);
        }
        catch (Exception e) when (e is UnauthorizedAccessException or SecurityException or IOException)
        {
            return false;
        }

        NotifyAssociationsChanged();
        return true;
    }

    public bool Unregister()
    {
        try
        {
            // First: Windows stops offering the app before its keys disappear.
            using (var apps = Registry.CurrentUser.OpenSubKey(RegisteredApplicationsKey, writable: true))
                apps?.DeleteValue(AppName, throwOnMissingValue: false);

            Registry.CurrentUser.DeleteSubKeyTree(AppKey, throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree(ProgIdKey, throwOnMissingSubKey: false);
        }
        catch (Exception e) when (e is UnauthorizedAccessException or SecurityException or IOException)
        {
            return false;
        }

        NotifyAssociationsChanged();
        return true;
    }

    public bool OpenDefaultAppsSettings()
    {
        // The app's own page, where HTTP and HTTPS are set. Only used while the
        // app is registered: right after registering, or from its button.
        var uri = "ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(AppName);

        try
        {
            // UseShellExecute: Windows opens the link with its handler, the
            // Settings app, as Win+R would. Dispose only releases our handle.
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    private static bool IsListedInRegisteredApplications()
    {
        using var apps = Registry.CurrentUser.OpenSubKey(RegisteredApplicationsKey);
        return apps?.GetValue(AppName) is not null;
    }

    /// <summary>
    /// <c>"C:\path\app.exe" "%1"</c> → <c>C:\path\app.exe</c>; null if the
    /// command isn't in the form <see cref="Register"/> writes.
    /// </summary>
    private static string? ExecutableFromCommand(string? command)
    {
        if (command is null || !command.StartsWith('"'))
            return null;

        var closingQuote = command.IndexOf('"', 1);
        return closingQuote > 1 ? command[1..closingQuote] : null;
    }

    /// <summary>
    /// Tells Windows that link and file handlers changed, the documented way to
    /// make its settings show the change at once.
    /// </summary>
    private static void NotifyAssociationsChanged() =>
        SHChangeNotify(ShcneAssocChanged, ShcnfIdList, IntPtr.Zero, IntPtr.Zero);

    private const int ShcneAssocChanged = 0x08000000;
    private const uint ShcnfIdList = 0x0000;

    // P/Invoke: a function of Windows' shell32.dll, called directly, since
    // .NET has no wrapper for it. The runtime finds it in the DLL by name.
    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}

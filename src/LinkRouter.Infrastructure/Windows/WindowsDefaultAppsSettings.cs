using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Infrastructure.Windows;

/// <summary>
/// Adapter for <see cref="IDefaultAppsSettings"/>: Windows' default-apps
/// settings. They list the app only while it is registered
/// (<see cref="WindowsLinkHandlerRegistration"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsDefaultAppsSettings : IDefaultAppsSettings
{
    public bool Open()
    {
        // The app's own page, where HTTP and HTTPS are set. Only used while the
        // app is registered: right after registering, or from its button.
        var uri = "ms-settings:defaultapps?registeredAppUser="
            + Uri.EscapeDataString(WindowsLinkHandlerRegistration.AppName);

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
}

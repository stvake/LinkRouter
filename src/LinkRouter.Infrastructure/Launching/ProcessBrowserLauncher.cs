using System.Diagnostics;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Launching;

/// <summary>
/// Adapter for <see cref="IBrowserLauncher"/>, shared by Windows and Linux:
/// starting a process with one argument works the same on both.
///
/// The URL is passed through <see cref="ProcessStartInfo.ArgumentList"/>, which
/// .NET escapes as exactly one argument. Building an <c>Arguments</c> string by
/// hand would let a URL containing <c>"</c> break out of the quotes and inject
/// extra flags into the browser's command line.
/// </summary>
public sealed class ProcessBrowserLauncher : IBrowserLauncher
{
    public bool TryLaunch(Browser browser, string url)
    {
        if (!File.Exists(browser.ExecutablePath))
            return false; // expected case (browser moved/uninstalled): reported, not thrown

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = browser.ExecutablePath,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(url);

            // Dispose only releases our handle to the process; the browser keeps running.
            Process.Start(startInfo)?.Dispose();
            return true;
        }
        catch (Exception)
        {
            // Whatever the reason (not a program, no permission), the popup shows a
            // warning and stays open, so the user can pick another browser.
            return false;
        }
    }
}

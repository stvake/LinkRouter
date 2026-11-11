using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Starts a browser process with a URL. A port so that use cases can be tested
/// with a fake launcher instead of starting real processes.
/// </summary>
public interface IBrowserLauncher
{
    /// <returns>
    /// True if the process was started; false if it couldn't be, e.g. the
    /// executable no longer exists. That expected case is reported through the
    /// return value, not an exception, so the UI can show a warning.
    /// </returns>
    bool TryLaunch(Browser browser, string url);
}

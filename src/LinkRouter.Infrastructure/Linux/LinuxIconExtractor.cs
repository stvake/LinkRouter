using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Adapter for <see cref="IIconExtractor"/> on Linux.
///
/// TODO:
/// executables carry no icon on Linux. Find the browser's desktop entry
/// (a .desktop file in ~/.local/share/applications or /usr/share/applications)
/// whose Exec= runs the browser's executable, take the Icon= name from it, look
/// that name up as a PNG in the hicolor icon theme
/// (icons/hicolor/&lt;size&gt;x&lt;size&gt;/apps/) or /usr/share/pixmaps, and
/// copy it to icons/&lt;id&gt;.png in the data folder (the constructor will
/// then need the data directory). SVG-only icons can't be shown by the popup.
/// Best done together with Linux browser detection, which reads the same
/// .desktop files.
///
/// </summary>
public sealed class LinuxIconExtractor : IIconExtractor
{
    public string? ExtractIcon(Browser browser)
    {
        return null;
    }
}

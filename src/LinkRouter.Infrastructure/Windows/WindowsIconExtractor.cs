using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Infrastructure.Windows;

/// <summary>
/// Adapter for <see cref="IIconExtractor"/> on Windows: takes the icon embedded
/// in the browser's executable and saves it as <c>icons/&lt;id&gt;.png</c> in
/// the data folder.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsIconExtractor : IIconExtractor
{
    private readonly string _dataDirectory;

    public WindowsIconExtractor(string dataDirectory)
    {
        _dataDirectory = dataDirectory;
    }

    public string? ExtractIcon(Browser browser)
    {
        var relativePath = $"icons/{browser.Id}.png";
        try
        {
            var fullPath = Path.Combine(_dataDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            return SaveIconAsPng(browser.ExecutablePath, fullPath) ? relativePath : null;
        }
        catch (Exception)
        {
            // Any failure just means "no icon": the popup shows the name instead.
            return null;
        }
    }

    /// <returns>False if the executable has no icon.</returns>
    private static bool SaveIconAsPng(string executablePath, string pngPath)
    {
        using var icon = Icon.ExtractAssociatedIcon(executablePath);
        if (icon is null)
            return false;

        using var bitmap = icon.ToBitmap();
        bitmap.Save(pngPath, ImageFormat.Png);
        return true;
    }
}

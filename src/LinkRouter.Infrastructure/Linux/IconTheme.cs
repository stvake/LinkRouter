namespace LinkRouter.Infrastructure.Linux;

/// <summary>
/// Finds the image file for a desktop entry's <c>Icon=</c> value, as a PNG
/// (freedesktop.org Icon Theme Specification, simplified). Only the
/// <c>hicolor</c> theme is searched: it is the fallback theme every
/// application installs its icon into, so it doesn't depend on the user's
/// chosen theme. SVG icons are skipped: the popup loads icons with Avalonia's
/// <c>Bitmap</c>, which can't read SVG (ADR-0023).
/// </summary>
internal static class IconTheme
{
    // The popup shows icons at 32 × 32 (ADR-0014): that size first, then the
    // nearest larger ones (scaled down, they stay sharp), then smaller ones.
    private static readonly int[] PreferredSizes = { 32, 48, 64, 96, 128, 256, 512, 24, 22, 16 };

    /// <returns>A PNG file for the icon, or null if there is none (e.g. only an SVG).</returns>
    public static string? FindPng(string icon)
    {
        if (Path.IsPathRooted(icon))
            return icon.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && File.Exists(icon) ? icon : null;

        var name = WithoutImageExtension(icon);
        var themes = IconDirectories().Select(directory => Path.Combine(directory, "hicolor")).ToList();

        foreach (var size in PreferredSizes)
        {
            foreach (var theme in themes)
            {
                var file = Path.Combine(theme, $"{size}x{size}", "apps", name + ".png");
                if (File.Exists(file))
                    return file;
            }
        }

        // The old place for application icons, outside any theme.
        var pixmap = Path.Combine("/usr/share/pixmaps", name + ".png");
        return File.Exists(pixmap) ? pixmap : null;
    }

    /// <summary>~/.icons, then the icons folder in each XDG data folder (Flatpak's exports included).</summary>
    private static IEnumerable<string> IconDirectories()
    {
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".icons");
        foreach (var dataDirectory in XdgDirectories.DataDirectories())
            yield return Path.Combine(dataDirectory, "icons");
    }

    /// <summary>
    /// An icon is named without an extension, but some entries add one anyway.
    /// Dots inside the name stay.
    /// </summary>
    private static string WithoutImageExtension(string icon)
    {
        foreach (var extension in new[] { ".png", ".svg", ".xpm" })
        {
            if (icon.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return icon[..^extension.Length];
        }
        return icon;
    }
}

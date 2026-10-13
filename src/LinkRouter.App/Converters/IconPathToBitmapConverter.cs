using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace LinkRouter.App.Converters;

/// <summary>
/// Turns a browser's <c>IconPath</c> (relative to the data folder) into an
/// image the popup can show. Null when there is no path or the file can't be
/// loaded; the popup then shows the browser's name instead.
/// </summary>
public sealed class IconPathToBitmapConverter : IValueConverter
{
    /// <summary>One shared instance, used from XAML via x:Static (like ObjectConverters).</summary>
    public static readonly IconPathToBitmapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string relativePath)
            return null;

        try
        {
            return new Bitmap(Path.Combine(CompositionRoot.DataDirectory, relativePath));
        }
        catch (Exception)
        {
            // Deleted or damaged icon file: fall back to the name, don't crash the popup.
            return null;
        }
    }

    // The binding is one-way (path → image); nothing is ever converted back.
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace LinkRouter.App.Views;

/// <summary>
/// The file picker for a browser's program, shared by the settings window
/// (Add) and the edit dialog (Change...).
/// </summary>
internal static class ExecutablePicker
{
    /// <param name="owner">The window the picker belongs to (a Window is a TopLevel).</param>
    /// <returns>The chosen file's path, or null if nothing was chosen.</returns>
    public static async Task<string?> PickAsync(TopLevel owner)
    {
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose the browser's program",
            AllowMultiple = false,
            // Windows programs end in .exe; on Linux they have no extension, so no filter there.
            FileTypeFilter = OperatingSystem.IsWindows()
                ? new[]
                {
                    new FilePickerFileType("Programs") { Patterns = new[] { "*.exe" } },
                    FilePickerFileTypes.All,
                }
                : null,
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }
}

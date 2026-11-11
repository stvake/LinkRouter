using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LinkRouter.App.ViewModels;

namespace LinkRouter.App.Views;

/// <summary>
/// Code-behind stays thin: it routes button clicks to the view model and owns
/// the two things only a window can do, the file picker and the add dialog.
/// Closes with true when Windows Settings was opened for the link-handler
/// registration: the popup then closes the app, whose windows are topmost and
/// would cover Windows Settings. Otherwise (Close, Esc) it closes with false.
/// </summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        // Enter in the "exclude a site" box excludes it, like the button.
        ExcludeBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter)
                return;
            ViewModel?.ExcludeNewDomain();
            e.Handled = true;
        };
    }

    private SettingsViewModel? ViewModel => DataContext as SettingsViewModel;

    private void OnRemoveClick(object? sender, RoutedEventArgs e) => ViewModel?.RemoveSelected();

    private void OnDetectClick(object? sender, RoutedEventArgs e) => ViewModel?.DetectBrowsers();

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    // Static text, so no view model; closing it returns to the settings window.
    private async void OnHelpClick(object? sender, RoutedEventArgs e) => await new HelpWindow().ShowDialog(this);

    private void OnExcludeClick(object? sender, RoutedEventArgs e) => ViewModel?.ExcludeNewDomain();

    private void OnRemoveExcludedClick(object? sender, RoutedEventArgs e) => ViewModel?.RemoveSelectedExcludedDomain();

    private void OnSaveRulesClick(object? sender, RoutedEventArgs e) => ViewModel?.SaveRules();

    private void OnRegisterClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.LinkHandler?.Register() == true)
            Close(true);
    }

    private void OnUnregisterClick(object? sender, RoutedEventArgs e) => ViewModel?.LinkHandler?.Unregister();

    private void OnOpenDefaultAppsClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.LinkHandler?.OpenDefaultAppsSettings() == true)
            Close(true);
    }

    /// <summary>
    /// Pick an executable, show what adding it would do, and add (or update)
    /// it if the user confirms. "async void" is the usual form for an event
    /// handler that awaits: nothing waits for it to finish.
    /// </summary>
    private async void OnAddClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
            return;

        var executablePath = await PickExecutableAsync();
        if (executablePath is null)
            return; // the picker was cancelled

        var dialog = new AddBrowserDialog { DataContext = viewModel.CreateAddBrowser(executablePath) };
        var saved = await dialog.ShowDialog<bool>(this);

        if (saved)
            viewModel.ReloadBrowsers();
    }

    /// <returns>The chosen file's path, or null if nothing was chosen.</returns>
    private async Task<string?> PickExecutableAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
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

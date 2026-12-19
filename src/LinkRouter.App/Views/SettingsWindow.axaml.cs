using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LinkRouter.App.ViewModels;

namespace LinkRouter.App.Views;

/// <summary>
/// Code-behind stays thin: it routes button clicks to the view model and owns
/// what only a window can do: the file picker and the add and edit dialogs.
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
            ViewModel?.ExcludedSitesSection.ExcludeNewDomain();
            e.Handled = true;
        };
    }

    private SettingsViewModel? ViewModel => DataContext as SettingsViewModel;

    private void OnRemoveClick(object? sender, RoutedEventArgs e) => ViewModel?.BrowsersSection.RemoveSelected();

    private void OnDetectClick(object? sender, RoutedEventArgs e) => ViewModel?.BrowsersSection.DetectBrowsers();

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    // Static text, so no view model; closing it returns to the settings window.
    private async void OnHelpClick(object? sender, RoutedEventArgs e) => await new HelpWindow().ShowDialog(this);

    private void OnExcludeClick(object? sender, RoutedEventArgs e) => ViewModel?.ExcludedSitesSection.ExcludeNewDomain();

    private void OnRemoveExcludedClick(object? sender, RoutedEventArgs e) => ViewModel?.ExcludedSitesSection.RemoveSelected();

    private void OnSaveRulesClick(object? sender, RoutedEventArgs e) => ViewModel?.RulesSection.Save();

    private void OnClearHistoryClick(object? sender, RoutedEventArgs e) => ViewModel?.HistorySection.Clear();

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

        var executablePath = await ExecutablePicker.PickAsync(this);
        if (executablePath is null)
            return; // the picker was cancelled

        if (viewModel.BrowsersSection.CreateAddBrowser(executablePath) is not { } addViewModel)
            return; // the browser list couldn't be read; the section says so

        var dialog = new AddBrowserDialog { DataContext = addViewModel };
        var saved = await dialog.ShowDialog<bool>(this);

        if (saved)
            viewModel.BrowsersSection.Reload();
    }

    /// <summary>Change the selected browser's name or program in a dialog.</summary>
    private async void OnEditClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel || viewModel.CreateEditBrowser() is not { } editViewModel)
            return;

        var dialog = new EditBrowserDialog { DataContext = editViewModel };
        var saved = await dialog.ShowDialog<bool>(this);

        if (saved)
            viewModel.ReloadAfterEdit(editViewModel);
    }
}

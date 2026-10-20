using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LinkRouter.App.ViewModels;

namespace LinkRouter.App.Views;

/// <summary>
/// Code-behind stays thin: it only routes keys, clicks and focus, no decision logic.
/// Focus rules:
///   - On open, the browser list has focus, so the arrow keys pick a browser.
///   - While the URL box has focus, Left/Right move the text cursor.
///   - Esc in the URL box returns focus to the browser list; Esc elsewhere closes.
///   - Enter confirms from anywhere.
/// A click on a browser tile launches it, like Enter.
/// The Settings button opens the settings window; when it closes, the browser
/// row is loaded again, since browsers may have been added or removed.
/// </summary>
public partial class PopupWindow : Window
{
    public PopupWindow()
    {
        InitializeComponent();
        // Tunnel = the window sees keys before the focused control does.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        // handledEventsToo: the click also selects the tile, and the list may
        // mark the event as handled while doing that; we still want to see it.
        BrowserList.AddHandler(TappedEvent, OnBrowserListTapped, handledEventsToo: true);
        Opened += (_, _) => FocusBrowserList();
    }

    private bool IsUrlBoxFocused => UrlBox.IsKeyboardFocusWithin;

    private void FocusBrowserList()
    {
        // Focus the selected tile if it exists, otherwise the list itself.
        var selected = BrowserList.ContainerFromIndex(BrowserList.SelectedIndex);
        if (selected is null || !selected.Focus())
            BrowserList.Focus();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not PopupViewModel vm)
            return;

        switch (e.Key)
        {
            case Key.Left when !IsUrlBoxFocused:
                vm.MoveSelectionLeft();
                e.Handled = true;
                break;

            case Key.Right when !IsUrlBoxFocused:
                vm.MoveSelectionRight();
                e.Handled = true;
                break;

            case Key.Enter:
                LaunchSelected(vm);
                e.Handled = true;
                break;

            case Key.Escape when IsUrlBoxFocused:
                FocusBrowserList();
                e.Handled = true;
                break;

            case Key.Escape:
                Close();
                e.Handled = true;
                break;
        }
    }

    /// <summary>
    /// A click (tap) on a tile selects that browser and launches it.
    /// </summary>
    private void OnBrowserListTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not PopupViewModel vm)
            return;

        // The click lands on something inside a tile (icon or name);
        // walk up the visual tree to the tile itself.
        var tile = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        if (tile is null)
            return;

        vm.SelectedIndex = BrowserList.IndexFromContainer(tile);
        LaunchSelected(vm);
        e.Handled = true;
    }

    private async void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PopupViewModel vm)
            return;

        // ShowDialog: the popup is blocked until the settings window closes.
        await new SettingsWindow { DataContext = vm.CreateSettings() }.ShowDialog(this);

        vm.ReloadBrowsers();
        FocusBrowserList();
    }

    /// <summary>Shared by Enter and a click on a tile.</summary>
    private void LaunchSelected(PopupViewModel vm)
    {
        // On failure the view model sets WarningMessage and the popup stays open.
        if (vm.ConfirmSelection())
            Close();
    }
}

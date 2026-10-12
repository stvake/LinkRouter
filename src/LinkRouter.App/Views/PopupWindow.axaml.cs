using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LinkRouter.App.ViewModels;

namespace LinkRouter.App.Views;

/// <summary>
/// Code-behind stays thin: it only routes keys and focus, no decision logic.
/// Focus rules:
///   - On open, the browser list has focus, so the arrow keys pick a browser.
///   - While the URL box has focus, Left/Right move the text cursor.
///   - Esc in the URL box returns focus to the browser list; Esc elsewhere closes.
///   - Enter confirms from anywhere.
/// </summary>
public partial class PopupWindow : Window
{
    public PopupWindow()
    {
        InitializeComponent();
        // Tunnel = the window sees keys before the focused control does.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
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
                // On failure the view model sets WarningMessage and the popup stays open.
                if (vm.ConfirmSelection())
                    Close();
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
}

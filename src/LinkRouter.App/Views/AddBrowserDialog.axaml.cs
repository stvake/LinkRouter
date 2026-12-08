using Avalonia.Controls;
using Avalonia.Interactivity;
using LinkRouter.App.ViewModels;

namespace LinkRouter.App.Views;

/// <summary>
/// Asks the user to confirm a browser added by hand. Closes with true if the
/// choice was saved, false if cancelled (also when closed with its X button:
/// ShowDialog then gives the default value, false). A save that failed leaves
/// it open, with a warning.
/// </summary>
public partial class AddBrowserDialog : Window
{
    public AddBrowserDialog()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll(); // typing replaces the suggested name
        };
    }

    private AddBrowserViewModel? ViewModel => DataContext as AddBrowserViewModel;

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.Add() == true)
            Close(true);
    }

    private void OnUpdateClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.Update() == true)
            Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}

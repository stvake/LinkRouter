using Avalonia.Controls;
using Avalonia.Interactivity;
using LinkRouter.App.ViewModels;

namespace LinkRouter.App.Views;

/// <summary>
/// Changes a configured browser's name or program. Closes with true if the
/// change was saved, false if cancelled (Cancel or Esc). A save that failed
/// leaves it open, with a warning.
/// </summary>
public partial class EditBrowserDialog : Window
{
    public EditBrowserDialog()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll(); // typing replaces the name
        };
    }

    private EditBrowserViewModel? ViewModel => DataContext as EditBrowserViewModel;

    private async void OnChangeProgramClick(object? sender, RoutedEventArgs e)
    {
        var executablePath = await ExecutablePicker.PickAsync(this);
        if (executablePath is not null)
            ViewModel?.ChangeProgram(executablePath);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.Save() == true)
            Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}

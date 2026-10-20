using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LinkRouter.App.Views;

/// <summary>What the user chose in the first-run prompt.</summary>
public enum FirstRunChoice
{
    DetectBrowsers,
    SetUpManually,
}

/// <summary>
/// Asked when no browser list has been saved yet (IsFirstRunQuery). Closes
/// with the user's <see cref="FirstRunChoice"/>, or with null if the window
/// was closed without choosing; the question is then asked again next time.
/// </summary>
public partial class FirstRunDialog : Window
{
    public FirstRunDialog()
    {
        InitializeComponent();
        Opened += (_, _) => DetectButton.Focus(); // Enter or Space picks the usual choice
    }

    private void OnDetectClick(object? sender, RoutedEventArgs e) => Close(FirstRunChoice.DetectBrowsers);

    private void OnSetUpClick(object? sender, RoutedEventArgs e) => Close(FirstRunChoice.SetUpManually);
}

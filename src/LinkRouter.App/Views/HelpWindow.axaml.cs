using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LinkRouter.App.Views;

/// <summary>
/// Opened from the settings window: the controls, how suggestions work, and
/// how to set up browsers and the link handling. Static text, so no view model.
/// Closes with its button or Esc.
/// </summary>
public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
        // Registering as the link handler exists only on Windows (ADR-0020).
        LinkHandlingSection.IsVisible = OperatingSystem.IsWindows();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using LinkRouter.App.Views;
using LinkRouter.Core.Application;

namespace LinkRouter.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // The OS passes the clicked link as the first argument.
            var link = LinkParser.Parse(desktop.Args?.FirstOrDefault(), DateTimeOffset.UtcNow);
            if (link is null)
            {
                // No valid http/https URL: nothing to show, exit.
                Dispatcher.UIThread.Post(() => desktop.Shutdown());
                return;
            }

            desktop.MainWindow = new PopupWindow { DataContext = CompositionRoot.Build(link) };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

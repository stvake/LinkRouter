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
            // The OS passes the clicked link as the first argument. Started
            // directly (no argument), the popup opens with an empty URL bar.
            var argument = desktop.Args?.FirstOrDefault();
            var link = LinkParser.Parse(argument, DateTimeOffset.UtcNow);
            if (argument is not null && link is null)
            {
                // An argument that isn't a valid http/https URL: nothing to show, exit.
                Dispatcher.UIThread.Post(() => desktop.Shutdown());
                return;
            }

            desktop.MainWindow = new PopupWindow { DataContext = CompositionRoot.Build(link) };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

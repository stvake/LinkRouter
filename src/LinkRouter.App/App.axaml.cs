using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using LinkRouter.App.ViewModels;
using LinkRouter.App.Views;
using LinkRouter.Core.Application.UseCases;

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

            var root = CompositionRoot.Build();
            var browsers = root.SuggestBrowserQuery.Handle(link);

            // TEMPORARY: there is no first-run prompt or browser management UI
            // yet, so an empty browser list is filled by auto-detection.
            // TODO: Replace with a first-run prompt and add UI.
            if (browsers.Count == 0)
            {
                root.AddBrowsersCommand.AddDetected();
                browsers = root.SuggestBrowserQuery.Handle(link);
            }

            var vm = new PopupViewModel(link, browsers, root.RecordChoiceCommand);
            desktop.MainWindow = new PopupWindow { DataContext = vm };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

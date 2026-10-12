using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using LinkRouter.App.ViewModels;
using LinkRouter.App.Views;
using LinkRouter.Core.Application.Dtos;

namespace LinkRouter.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var link = ArgvParser.ParseLinkFromArgs(desktop.Args ?? Array.Empty<string>());
            if (link is null)
            {
                // No valid URL: nothing to show, exit.
                Dispatcher.UIThread.Post(() => desktop.Shutdown());
                return;
            }

            var root = CompositionRoot.Build();

            // TEMPORARY: there is no first-run prompt or browser management UI
            // yet, so an empty browser list is filled by auto-detection.
            // TODO: Replace with a first-run prompt and add UI.
            if (root.BrowserRepository.GetAll().Count == 0)
                foreach (var browser in root.BrowserAutoDetector.DetectInstalledBrowsers())
                    root.BrowserRepository.Add(browser);

            var browsers = root.SuggestBrowserQuery.Handle(link);

            var vm = new PopupViewModel(link, browsers, root.RecordChoiceCommand);
            desktop.MainWindow = new PopupWindow { DataContext = vm };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

/// <summary>Turns the command-line arguments into the clicked link.</summary>
internal static class ArgvParser
{
    /// <returns>The link from the first argument, or null if there is no valid absolute URL.</returns>
    public static LinkDto? ParseLinkFromArgs(string[] args)
    {
        if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
            return null;

        var rawUrl = args[0];

        if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri))
            return null;

        var domain = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
            ? uri.Host[4..]
            : uri.Host;

        return new LinkDto(rawUrl, domain.ToLowerInvariant(), DateTimeOffset.UtcNow);
    }
}

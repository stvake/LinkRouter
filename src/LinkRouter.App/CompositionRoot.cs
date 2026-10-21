using LinkRouter.App.ViewModels;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Application.UseCases;
using LinkRouter.Infrastructure.FileSystem;
using LinkRouter.Infrastructure.Launching;
using LinkRouter.Infrastructure.Linux;
using LinkRouter.Infrastructure.Storage;
using LinkRouter.Infrastructure.Windows;

namespace LinkRouter.App;

/// <summary>
/// The one place that knows both Core's ports and Infrastructure's adapters,
/// and wires them together for the running OS, up to the popup's view model.
/// Plain constructor calls, no DI container: at this size this file doubles
/// as a readable map of the app.
/// </summary>
internal static class CompositionRoot
{
    /// <summary>
    /// All data lives next to the executable. Also read by the popup's icon
    /// converter, which resolves icon paths relative to this folder.
    /// </summary>
    public static string DataDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "data");

    /// <summary>
    /// Builds the popup's view model for a clicked link (null when the app was
    /// started directly), with everything it needs.
    /// </summary>
    public static PopupViewModel Build(LinkDto? link)
    {
        // ---- Adapters ----
        IBrowserAutoDetector autoDetector;
        IIconExtractor iconExtractor;
        if (OperatingSystem.IsWindows())
        {
            autoDetector = new WindowsBrowserAutoDetector();
            iconExtractor = new WindowsIconExtractor(DataDirectory);
        }
        else if (OperatingSystem.IsLinux())
        {
            autoDetector = new LinuxBrowserAutoDetector();
            iconExtractor = new LinuxIconExtractor();
        }
        else
        {
            throw new PlatformNotSupportedException("LinkRouter only targets Windows and Linux.");
        }

        var browserRepository = new JsonBrowserRepository(DataDirectory);
        var preferenceStore = new JsonPreferenceStore(DataDirectory);
        var launcher = new ProcessBrowserLauncher(); // the same on both OSes
        var fileSystem = new LocalFileSystem();       // the same on both OSes

        // ---- Use cases ----
        var suggestBrowser = new SuggestBrowserQuery(browserRepository, preferenceStore);
        var recordChoice = new RecordChoiceCommand(browserRepository, preferenceStore, launcher);
        var addBrowsers = new AddBrowsersCommand(browserRepository, autoDetector, iconExtractor, fileSystem);
        var isFirstRun = new IsFirstRunQuery(browserRepository);
        var listBrowsers = new ListBrowsersQuery(browserRepository);
        var previewManualAdd = new PreviewManualAddQuery(browserRepository, autoDetector);
        var removeBrowser = new RemoveBrowserCommand(browserRepository);
        var listExcludedDomains = new ListExcludedDomainsQuery(preferenceStore);
        var setDomainExcluded = new SetDomainExcludedCommand(preferenceStore);

        // ---- View models ----
        return new PopupViewModel(
            link,
            suggestBrowser,
            recordChoice,
            addBrowsers,
            isFirstRun,
            createSettings: () => new SettingsViewModel(
                listBrowsers,
                previewManualAdd,
                addBrowsers,
                removeBrowser,
                listExcludedDomains,
                setDomainExcluded));
    }
}

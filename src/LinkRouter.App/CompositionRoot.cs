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
/// and wires them together for the running OS. Plain constructor calls, no DI
/// container: at this size this file doubles as a readable map of the app.
/// </summary>
internal sealed class CompositionRoot
{
    /// <summary>
    /// All data lives next to the executable. Also read by the popup's icon
    /// converter, which resolves icon paths relative to this folder.
    /// </summary>
    public static string DataDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "data");

    public required SuggestBrowserQuery SuggestBrowserQuery { get; init; }
    public required RecordChoiceCommand RecordChoiceCommand { get; init; }
    public required AddBrowsersCommand AddBrowsersCommand { get; init; }
    public required ListBrowsersQuery ListBrowsersQuery { get; init; }
    public required PreviewManualAddQuery PreviewManualAddQuery { get; init; }
    public required RemoveBrowserCommand RemoveBrowserCommand { get; init; }
    public required ListExcludedDomainsQuery ListExcludedDomainsQuery { get; init; }
    public required SetDomainExcludedCommand SetDomainExcludedCommand { get; init; }
    public required IsFirstRunQuery IsFirstRunQuery { get; init; }

    public static CompositionRoot Build()
    {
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

        return new CompositionRoot
        {
            SuggestBrowserQuery = new SuggestBrowserQuery(browserRepository, preferenceStore),
            RecordChoiceCommand = new RecordChoiceCommand(browserRepository, preferenceStore, launcher),
            AddBrowsersCommand = new AddBrowsersCommand(browserRepository, autoDetector, iconExtractor, fileSystem),
            ListBrowsersQuery = new ListBrowsersQuery(browserRepository),
            PreviewManualAddQuery = new PreviewManualAddQuery(browserRepository, autoDetector),
            RemoveBrowserCommand = new RemoveBrowserCommand(browserRepository),
            ListExcludedDomainsQuery = new ListExcludedDomainsQuery(preferenceStore),
            SetDomainExcludedCommand = new SetDomainExcludedCommand(preferenceStore),
            IsFirstRunQuery = new IsFirstRunQuery(browserRepository)
        };
    }
}

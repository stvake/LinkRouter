using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Application.UseCases;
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
    public required SuggestBrowserQuery SuggestBrowserQuery { get; init; }
    public required RecordChoiceCommand RecordChoiceCommand { get; init; }
    public required IBrowserRepository BrowserRepository { get; init; }
    public required IBrowserAutoDetector BrowserAutoDetector { get; init; }

    public static CompositionRoot Build()
    {
        // All data lives next to the executable.
        var dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");

        IBrowserAutoDetector autoDetector;
        if (OperatingSystem.IsWindows())
            autoDetector = new WindowsBrowserAutoDetector();
        else if (OperatingSystem.IsLinux())
            autoDetector = new LinuxBrowserAutoDetector();
        else
            throw new PlatformNotSupportedException("LinkRouter only targets Windows and Linux.");

        var browserRepository = new JsonBrowserRepository(dataDirectory);
        var preferenceStore = new JsonPreferenceStore(dataDirectory);
        var launcher = new ProcessBrowserLauncher(); // the same on both OSes

        return new CompositionRoot
        {
            SuggestBrowserQuery = new SuggestBrowserQuery(browserRepository, preferenceStore),
            RecordChoiceCommand = new RecordChoiceCommand(browserRepository, preferenceStore, launcher),
            BrowserRepository = browserRepository,
            BrowserAutoDetector = autoDetector
        };
    }
}

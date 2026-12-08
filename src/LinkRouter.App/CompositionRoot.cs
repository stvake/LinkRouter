using LinkRouter.App.ViewModels;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Application.UseCases.ExcludedDomains;
using LinkRouter.Core.Application.UseCases.LinkHandling;
using LinkRouter.Core.Application.UseCases.Rules;
using LinkRouter.Core.Application.UseCases.Suggestion;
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
        ILinkHandlerRegistration? linkHandlerRegistration;
        if (OperatingSystem.IsWindows())
        {
            autoDetector = new WindowsBrowserAutoDetector();
            iconExtractor = new WindowsIconExtractor(DataDirectory);
            linkHandlerRegistration = new WindowsLinkHandlerRegistration();
        }
        else if (OperatingSystem.IsLinux())
        {
            autoDetector = new LinuxBrowserAutoDetector(ownExecutablePath: Environment.ProcessPath);
            iconExtractor = new LinuxIconExtractor(DataDirectory);
            linkHandlerRegistration = new LinuxLinkHandlerRegistration(
                iconPath: Path.Combine(AppContext.BaseDirectory, "Assets", "link-router.png"));
        }
        else
        {
            throw new PlatformNotSupportedException("LinkRouter only targets Windows and Linux.");
        }

        var browserRepository = new JsonBrowserRepository(DataDirectory);
        var historyStore = new JsonHistoryStore(DataDirectory);
        var excludedDomainsStore = new JsonExcludedDomainsStore(DataDirectory);
        var ruleStore = new TextRuleStore(DataDirectory);
        var launcher = new ProcessBrowserLauncher(); // the same on both OSes
        var fileSystem = new LocalFileSystem();       // the same on both OSes

        // ---- Use cases ----
        var suggestBrowser = new SuggestBrowserQuery(browserRepository, historyStore, excludedDomainsStore, ruleStore);
        var recordChoice = new RecordChoiceCommand(browserRepository, historyStore, excludedDomainsStore, ruleStore, launcher);
        var addBrowsers = new AddBrowsersCommand(browserRepository, historyStore, autoDetector, iconExtractor, fileSystem);
        var editBrowser = new EditBrowserCommand(browserRepository, iconExtractor, ruleStore);
        var programInUse = new ProgramInUseQuery(browserRepository);
        var isFirstRun = new IsFirstRunQuery(browserRepository);
        var listBrowsers = new ListBrowsersQuery(browserRepository);
        var previewManualAdd = new PreviewManualAddQuery(browserRepository, autoDetector);
        var removeBrowser = new RemoveBrowserCommand(browserRepository);
        var listExcludedDomains = new ListExcludedDomainsQuery(excludedDomainsStore);
        var setDomainExcluded = new SetDomainExcludedCommand(excludedDomainsStore);
        var clearHistory = new ClearHistoryCommand(historyStore);
        var getRules = new GetRulesQuery(ruleStore);
        var saveRules = new SaveRulesCommand(ruleStore);

        // Link-handler registration, for the running executable ("this copy").
        // Without an adapter (or, rarely, without a known executable path) the
        // settings window gets no LinkHandlerViewModel and hides the section.
        Func<LinkHandlerViewModel>? createLinkHandler = null;
        var executablePath = Environment.ProcessPath;
        if (linkHandlerRegistration is not null && executablePath is not null)
        {
            var getLinkHandlerStatus = new GetLinkHandlerStatusQuery(linkHandlerRegistration, executablePath);
            var registerLinkHandler = new RegisterLinkHandlerCommand(linkHandlerRegistration, executablePath);
            var unregisterLinkHandler = new UnregisterLinkHandlerCommand(linkHandlerRegistration);
            var openDefaultApps = new OpenDefaultAppsSettingsCommand(linkHandlerRegistration);
            createLinkHandler = () => new LinkHandlerViewModel(
                getLinkHandlerStatus, registerLinkHandler, unregisterLinkHandler, openDefaultApps
                );
        }

        // ---- View models ----
        return new PopupViewModel(
            link,
            suggestBrowser,
            recordChoice,
            addBrowsers,
            isFirstRun,
            createSettings: () => new SettingsViewModel(
                new BrowsersSectionViewModel(
                    listBrowsers, previewManualAdd, addBrowsers, editBrowser, programInUse, removeBrowser
                    ),
                new RulesSectionViewModel(getRules, saveRules),
                new ExcludedSitesSectionViewModel(listExcludedDomains, setDomainExcluded),
                new HistorySectionViewModel(clearHistory),
                createLinkHandler?.Invoke()));
    }
}

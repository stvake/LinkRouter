using System.Collections.ObjectModel;
using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the settings window: the configured browsers and the
/// excluded sites, and the actions on them; on Windows also the link-handler
/// registration, in its own view model (<see cref="LinkHandler"/>).
/// Every change goes through a Core use case and is saved at once, after which
/// the list is loaded again, so it always shows what is stored.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ListBrowsersQuery _listBrowsers;
    private readonly PreviewManualAddQuery _previewManualAdd;
    private readonly AddBrowsersCommand _addBrowsers;
    private readonly RemoveBrowserCommand _removeBrowser;
    private readonly ListExcludedDomainsQuery _listExcludedDomains;
    private readonly SetDomainExcludedCommand _setDomainExcluded;

    private ConfiguredBrowserDto? _selectedBrowser;
    private string? _selectedExcludedDomain;
    private string _newExcludedDomain = "";
    private string? _excludeWarning;

    public SettingsViewModel(
        ListBrowsersQuery listBrowsers,
        PreviewManualAddQuery previewManualAdd,
        AddBrowsersCommand addBrowsers,
        RemoveBrowserCommand removeBrowser,
        ListExcludedDomainsQuery listExcludedDomains,
        SetDomainExcludedCommand setDomainExcluded,
        LinkHandlerViewModel? linkHandler)
    {
        _listBrowsers = listBrowsers;
        _previewManualAdd = previewManualAdd;
        _addBrowsers = addBrowsers;
        _removeBrowser = removeBrowser;
        _listExcludedDomains = listExcludedDomains;
        _setDomainExcluded = setDomainExcluded;
        LinkHandler = linkHandler;

        Reload();
        ReloadExcludedDomains();
    }

    /// <summary>
    /// The "Link handling" section; null where the OS has no registration
    /// adapter (Linux for now), and the section is then hidden.
    /// </summary>
    public LinkHandlerViewModel? LinkHandler { get; }

    // ---- Browsers ----

    public ObservableCollection<ConfiguredBrowserDto> Browsers { get; } = new();

    public ConfiguredBrowserDto? SelectedBrowser
    {
        get => _selectedBrowser;
        set
        {
            if (SetField(ref _selectedBrowser, value))
                OnPropertyChanged(nameof(CanRemove));
        }
    }

    public bool CanRemove => SelectedBrowser is not null;

    public void RemoveSelected()
    {
        if (SelectedBrowser is null)
            return;

        _removeBrowser.Handle(SelectedBrowser.Id);
        Reload();
    }

    /// <summary>Runs auto-detection again: adds new browsers, updates moved ones.</summary>
    public void DetectBrowsers()
    {
        _addBrowsers.AddDetected();
        Reload();
    }

    /// <summary>
    /// The view model for the add-browser dialog, for an executable the user
    /// picked. It already knows which configured browsers the executable may
    /// be (nothing is changed yet); the dialog saves the user's choice itself.
    /// </summary>
    public AddBrowserViewModel CreateAddBrowser(string executablePath) =>
        new(executablePath, _previewManualAdd.Handle(executablePath), _addBrowsers);

    /// <summary>Loads the list again, e.g. after the add-browser dialog saved something.</summary>
    public void Reload()
    {
        Browsers.Clear();
        foreach (var browser in _listBrowsers.Handle())
            Browsers.Add(browser);

        SelectedBrowser = null;
    }

    // ---- Excluded sites ----

    public ObservableCollection<string> ExcludedDomains { get; } = new();

    public string? SelectedExcludedDomain
    {
        get => _selectedExcludedDomain;
        set
        {
            if (SetField(ref _selectedExcludedDomain, value))
                OnPropertyChanged(nameof(CanRemoveExcludedDomain));
        }
    }

    public bool CanRemoveExcludedDomain => SelectedExcludedDomain is not null;

    /// <summary>What the user is typing into the "exclude a site" box.</summary>
    public string NewExcludedDomain
    {
        get => _newExcludedDomain;
        set => SetField(ref _newExcludedDomain, value);
    }

    /// <summary>Shown under the box when the typed text isn't a site. Null = nothing to show.</summary>
    public string? ExcludeWarning
    {
        get => _excludeWarning;
        private set => SetField(ref _excludeWarning, value);
    }

    /// <summary>
    /// Excludes the typed site: a domain or a whole link, normalized the same
    /// way as clicked links (lowercase, without "www."), so it matches them.
    /// </summary>
    public void ExcludeNewDomain()
    {
        var domain = LinkParser.ParseDomain(NewExcludedDomain);
        if (domain is null)
        {
            ExcludeWarning = "Enter a site, like youtube.com, or a link to it.";
            return;
        }

        _setDomainExcluded.Handle(domain, excluded: true);
        NewExcludedDomain = "";
        ExcludeWarning = null;
        ReloadExcludedDomains();
    }

    public void RemoveSelectedExcludedDomain()
    {
        if (SelectedExcludedDomain is null)
            return;

        _setDomainExcluded.Handle(SelectedExcludedDomain, excluded: false);
        ReloadExcludedDomains();
    }

    private void ReloadExcludedDomains()
    {
        ExcludedDomains.Clear();
        foreach (var domain in _listExcludedDomains.Handle())
            ExcludedDomains.Add(domain);

        SelectedExcludedDomain = null;
    }
}

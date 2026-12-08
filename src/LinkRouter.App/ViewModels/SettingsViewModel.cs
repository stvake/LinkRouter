using System.Collections.ObjectModel;
using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Application.UseCases.ExcludedDomains;
using LinkRouter.Core.Application.UseCases.Rules;
using LinkRouter.Core.Application.UseCases.Suggestion;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the settings window: the configured browsers, the excluded
/// sites, the history and the rules, and the actions on them; also the
/// link-handler registration, in its own view model (<see cref="LinkHandler"/>).
/// Every change goes through a Core use case and is saved at once, after which
/// the list is loaded again, so it always shows what is stored. The rules are
/// the exception: they are edited as text and saved with a button.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ListBrowsersQuery _listBrowsers;
    private readonly PreviewManualAddQuery _previewManualAdd;
    private readonly AddBrowsersCommand _addBrowsers;
    private readonly EditBrowserCommand _editBrowser;
    private readonly ProgramInUseQuery _programInUse;
    private readonly RemoveBrowserCommand _removeBrowser;
    private readonly ListExcludedDomainsQuery _listExcludedDomains;
    private readonly SetDomainExcludedCommand _setDomainExcluded;
    private readonly ClearHistoryCommand _clearHistory;
    private readonly GetRulesQuery _getRules;
    private readonly SaveRulesCommand _saveRules;

    private ConfiguredBrowserDto? _selectedBrowser;
    private string? _selectedExcludedDomain;
    private string _newExcludedDomain = "";
    private string? _excludeWarning;
    private string? _historyMessage;
    private string _rulesText = "";
    private string _savedRulesText = "";

    public SettingsViewModel(
        ListBrowsersQuery listBrowsers,
        PreviewManualAddQuery previewManualAdd,
        AddBrowsersCommand addBrowsers,
        EditBrowserCommand editBrowser,
        ProgramInUseQuery programInUse,
        RemoveBrowserCommand removeBrowser,
        ListExcludedDomainsQuery listExcludedDomains,
        SetDomainExcludedCommand setDomainExcluded,
        ClearHistoryCommand clearHistory,
        GetRulesQuery getRules,
        SaveRulesCommand saveRules,
        LinkHandlerViewModel? linkHandler)
    {
        _listBrowsers = listBrowsers;
        _previewManualAdd = previewManualAdd;
        _addBrowsers = addBrowsers;
        _editBrowser = editBrowser;
        _programInUse = programInUse;
        _removeBrowser = removeBrowser;
        _listExcludedDomains = listExcludedDomains;
        _setDomainExcluded = setDomainExcluded;
        _clearHistory = clearHistory;
        _getRules = getRules;
        _saveRules = saveRules;
        LinkHandler = linkHandler;

        ReloadBrowsers();
        ReloadExcludedDomains();
        ReloadRules();
    }

    /// <summary>
    /// The "Link handling" section; null where the OS has no registration
    /// adapter (neither Windows nor Linux), and the section is then hidden.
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
                OnPropertyChanged(nameof(HasSelectedBrowser));
        }
    }

    /// <summary>Edit and Remove act on the selected browser, so they need one.</summary>
    public bool HasSelectedBrowser => SelectedBrowser is not null;

    public void RemoveSelected()
    {
        if (SelectedBrowser is null)
            return;

        _removeBrowser.Handle(SelectedBrowser.Id);
        ReloadBrowsers();
    }

    /// <summary>Runs auto-detection again: adds new browsers, updates moved ones.</summary>
    public void DetectBrowsers()
    {
        _addBrowsers.AddDetected();
        ReloadBrowsers();
    }

    /// <summary>
    /// The view model for the add-browser dialog, for an executable the user
    /// picked. It already knows which configured browsers the executable may
    /// be (nothing is changed yet); the dialog saves the user's choice itself.
    /// </summary>
    public AddBrowserViewModel CreateAddBrowser(string executablePath) =>
        new(executablePath, _previewManualAdd.Handle(executablePath), _addBrowsers);

    /// <summary>
    /// The view model for the edit-browser dialog, for the selected browser;
    /// null if none is selected. The dialog saves the change itself.
    /// </summary>
    public EditBrowserViewModel? CreateEditBrowser()
    {
        if (SelectedBrowser is not { } selected)
            return null;

        var otherNames = Browsers.Where(b => b.Id != selected.Id).Select(b => b.Name).ToList();
        return new EditBrowserViewModel(selected, otherNames, HasUnsavedRules, _programInUse, _editBrowser);
    }

    /// <summary>
    /// After the edit dialog saved: loads the list again, and also the rules
    /// if Core reports that the rename changed the saved ones (ADR-0025).
    /// Unsaved rule edits are then replaced, as the dialog said; otherwise they stay.
    /// </summary>
    public void ReloadAfterEdit(EditBrowserViewModel edit)
    {
        ReloadBrowsers();
        if (edit.RulesRenamed)
            ReloadRules();
    }

    /// <summary>Loads the list again, e.g. after the add or edit dialog saved something.</summary>
    public void ReloadBrowsers()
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

    // ---- History ----

    /// <summary>Shown under the button after the history was cleared. Null = nothing to show.</summary>
    public string? HistoryMessage
    {
        get => _historyMessage;
        private set => SetField(ref _historyMessage, value);
    }

    /// <summary>
    /// Deletes the history at once, without asking, like Remove: only the
    /// learned pre-selections are lost, and they come back with new choices.
    /// </summary>
    public void ClearHistory()
    {
        HistoryMessage = _clearHistory.Handle()
            ? "History cleared."
            : "Couldn't clear the history right now. Try again.";
    }

    // ---- Rules ----

    /// <summary>The rules as they are being edited; stored only by <see cref="SaveRules"/>.</summary>
    public string RulesText
    {
        get => _rulesText;
        set
        {
            if (SetField(ref _rulesText, value))
                OnPropertyChanged(nameof(HasUnsavedRules));
        }
    }

    /// <summary>The text differs from what is stored; only then can it be saved.</summary>
    public bool HasUnsavedRules => RulesText != _savedRulesText;

    /// <summary>Saves the rules as written; lines that aren't valid rules are kept but ignored.</summary>
    public void SaveRules()
    {
        _saveRules.Handle(RulesText);
        ReloadRules();
    }

    private void ReloadRules()
    {
        _savedRulesText = _getRules.Handle();
        RulesText = _savedRulesText;
        OnPropertyChanged(nameof(HasUnsavedRules)); // also when the text itself didn't change
    }
}

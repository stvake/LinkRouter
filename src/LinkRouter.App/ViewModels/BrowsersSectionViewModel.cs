using System.Collections.ObjectModel;
using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// The settings window's "Browsers" section: the configured browsers and the
/// actions on them. Every change goes through a Core use case and is saved at
/// once, after which the list is loaded again, so it always shows what is stored.
/// The add and edit dialogs get their own view models from here.
/// </summary>
public sealed class BrowsersSectionViewModel : ViewModelBase
{
    private const string UnreadableMessage = "Couldn't read the browser list. Close the settings and open them again.";

    private readonly ListBrowsersQuery _listBrowsers;
    private readonly PreviewManualAddQuery _previewManualAdd;
    private readonly DetectBrowsersCommand _detectBrowsers;
    private readonly AddBrowserCommand _addBrowser;
    private readonly EditBrowserCommand _editBrowser;
    private readonly ProgramInUseQuery _programInUse;
    private readonly RemoveBrowserCommand _removeBrowser;

    private ConfiguredBrowserDto? _selectedBrowser;
    private bool _isEmpty;
    private string? _warning;

    public BrowsersSectionViewModel(
        ListBrowsersQuery listBrowsers,
        PreviewManualAddQuery previewManualAdd,
        DetectBrowsersCommand detectBrowsers,
        AddBrowserCommand addBrowser,
        EditBrowserCommand editBrowser,
        ProgramInUseQuery programInUse,
        RemoveBrowserCommand removeBrowser)
    {
        _listBrowsers = listBrowsers;
        _previewManualAdd = previewManualAdd;
        _detectBrowsers = detectBrowsers;
        _addBrowser = addBrowser;
        _editBrowser = editBrowser;
        _programInUse = programInUse;
        _removeBrowser = removeBrowser;

        Reload();
    }

    /// <summary>
    /// Raised after the list was loaded again, which follows every change to it.
    /// An event, so that this section doesn't need to know who depends on it.
    /// </summary>
    public event Action? Reloaded;

    public ObservableCollection<ConfiguredBrowserDto> Browsers { get; } = new();

    /// <summary>No browsers are configured. Not the same as a list that couldn't be read: <see cref="Warning"/> says that.</summary>
    public bool IsEmpty
    {
        get => _isEmpty;
        private set => SetField(ref _isEmpty, value);
    }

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

    /// <summary>Shown under the buttons when a change couldn't be saved, or the list couldn't be read. Null = nothing to show.</summary>
    public string? Warning
    {
        get => _warning;
        private set => SetField(ref _warning, value);
    }

    public void RemoveSelected()
    {
        if (SelectedBrowser is not { } selected)
            return;

        var saved = SaveAttempt.Run(() => _removeBrowser.Handle(selected.Id));
        Reload();
        if (!saved)
            Warning = SaveAttempt.FailedMessage;
    }

    /// <summary>Runs auto-detection again: adds new browsers, updates moved ones.</summary>
    public void DetectBrowsers()
    {
        // Partly done is possible (one browser saved, the next not): the reload shows what was saved.
        var saved = SaveAttempt.Run(_detectBrowsers.Handle);
        Reload();
        if (!saved)
            Warning = SaveAttempt.FailedMessage;
    }

    /// <summary>
    /// The view model for the add-browser dialog, for an executable the user
    /// picked. It already knows which configured browsers the executable may
    /// be (nothing is changed yet); the dialog saves the user's choice itself.
    /// </summary>
    /// <returns>Null if the browser list can't be read right now; <see cref="Warning"/> then says so.</returns>
    public AddBrowserViewModel? CreateAddBrowser(string executablePath)
    {
        try
        {
            return new AddBrowserViewModel(executablePath, _previewManualAdd.Handle(executablePath),
                Browsers.Select(b => b.Name).ToList(), _addBrowser);
        }
        catch (StorageException)
        {
            Warning = UnreadableMessage;
            return null;
        }
    }

    /// <summary>
    /// The view model for the edit-browser dialog, for the selected browser;
    /// null if none is selected. The dialog saves the change itself.
    /// </summary>
    /// <param name="hasUnsavedRules">Whether the rules section has unsaved edits, which a rename would replace.</param>
    public EditBrowserViewModel? CreateEditBrowser(bool hasUnsavedRules)
    {
        if (SelectedBrowser is not { } selected)
            return null;

        var otherNames = Browsers.Where(b => b.Id != selected.Id).Select(b => b.Name).ToList();
        return new EditBrowserViewModel(selected, otherNames, hasUnsavedRules, _programInUse, _editBrowser);
    }

    /// <summary>Loads the list again, e.g. after the add or edit dialog saved something.</summary>
    public void Reload()
    {
        Browsers.Clear();
        SelectedBrowser = null;
        Warning = null;

        try
        {
            foreach (var browser in _listBrowsers.Handle())
                Browsers.Add(browser);
            IsEmpty = Browsers.Count == 0;
        }
        catch (StorageException)
        {
            IsEmpty = false; // unknown
            Warning = UnreadableMessage;
        }

        Reloaded?.Invoke(); // calls whoever subscribed, if anyone did
    }
}

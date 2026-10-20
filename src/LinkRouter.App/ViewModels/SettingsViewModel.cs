using System.Collections.ObjectModel;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the settings window: the configured browsers and the
/// actions on them. Every change goes through a Core use case, after which
/// the list is loaded again, so it always shows what is stored.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ListBrowsersQuery _listBrowsers;
    private readonly PreviewManualAddQuery _previewManualAdd;
    private readonly AddBrowsersCommand _addBrowsers;
    private readonly RemoveBrowserCommand _removeBrowser;

    private ConfiguredBrowserDto? _selectedBrowser;

    public SettingsViewModel(
        ListBrowsersQuery listBrowsers,
        PreviewManualAddQuery previewManualAdd,
        AddBrowsersCommand addBrowsers,
        RemoveBrowserCommand removeBrowser)
    {
        _listBrowsers = listBrowsers;
        _previewManualAdd = previewManualAdd;
        _addBrowsers = addBrowsers;
        _removeBrowser = removeBrowser;

        Reload();
    }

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
}

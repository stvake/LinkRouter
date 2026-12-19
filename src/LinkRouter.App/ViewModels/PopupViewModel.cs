using System.Collections.ObjectModel;
using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Application.UseCases.Suggestion;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the popup: the state the window binds to (URL text, browser
/// list, selected index) and the actions it triggers. It holds no OS or file
/// logic of its own; loading goes through <see cref="SuggestBrowserQuery"/>,
/// launching and recording through <see cref="RecordChoiceCommand"/>.
/// </summary>
public sealed class PopupViewModel : ViewModelBase
{
    private const string NoBrowsersMessage = "No browsers configured. Add them in Settings.";
    private const string UnreadableBrowsersMessage = "Couldn't read the browser list. Close this window and try again.";

    private readonly LinkDto? _link; // null = started directly, without a link
    private readonly SuggestBrowserQuery _suggestBrowser;
    private readonly RecordChoiceCommand _recordChoice;
    private readonly AddBrowsersCommand _addBrowsers;
    private readonly Func<SettingsViewModel> _createSettings;

    private string _editableUrl;
    private int _selectedIndex = -1;
    private string? _warningMessage;
    private string _emptyRowMessage = NoBrowsersMessage; // why the browser row is empty, when it is

    /// <param name="createSettings">Makes the view model for a settings window, each time one is opened.</param>
    public PopupViewModel(
        LinkDto? link,
        SuggestBrowserQuery suggestBrowser,
        RecordChoiceCommand recordChoice,
        AddBrowsersCommand addBrowsers,
        IsFirstRunQuery isFirstRun,
        Func<SettingsViewModel> createSettings)
    {
        _link = link;
        _suggestBrowser = suggestBrowser;
        _recordChoice = recordChoice;
        _addBrowsers = addBrowsers;
        _createSettings = createSettings;
        _editableUrl = link?.RawUrl ?? "";
        IsFirstRun = isFirstRun.Handle();

        ReloadBrowsers();
    }

    /// <summary>No browser list saved yet: the window asks how to set browsers up.</summary>
    public bool IsFirstRun { get; }

    public ObservableCollection<BrowserDto> Browsers { get; } = new();

    public string EditableUrl
    {
        get => _editableUrl;
        set => SetField(ref _editableUrl, value);
    }

    public int SelectedIndex
    {
        get => _selectedIndex;
        // -1 = nothing selected (empty list). The ListBox writes back here
        // (two-way binding), so this must accept -1 and never throw.
        set
        {
            var clamped = Browsers.Count == 0 ? -1 : Math.Clamp(value, 0, Browsers.Count - 1);
            if (SetField(ref _selectedIndex, clamped))
                WarningMessage = null; // a launch warning was about the previously selected browser
        }
    }

    /// <summary>Shown under the browser row. Null = nothing to show.</summary>
    public string? WarningMessage
    {
        get => _warningMessage;
        private set => SetField(ref _warningMessage, value);
    }

    public void MoveSelectionLeft() => SelectedIndex--;
    public void MoveSelectionRight() => SelectedIndex++;

    public SettingsViewModel CreateSettings() => _createSettings();

    /// <summary>Runs auto-detection (the first-run choice) and shows what was found.</summary>
    public void DetectBrowsers()
    {
        var saved = SaveAttempt.Run(_addBrowsers.AddDetected);
        ReloadBrowsers(); // shows whatever was saved
        if (!saved)
            WarningMessage = SaveAttempt.FailedMessage;
    }

    /// <summary>
    /// Loads the browser row (again, e.g. after the settings window was
    /// closed) and selects the suggested browser, or the first one, so the
    /// arrow keys always have a starting point. If the browser list can't be
    /// read, the row is empty and a warning says so.
    /// </summary>
    public void ReloadBrowsers()
    {
        IReadOnlyList<BrowserDto> browsers;
        try
        {
            browsers = _suggestBrowser.Handle(_link);
            _emptyRowMessage = NoBrowsersMessage;
        }
        catch (StorageException)
        {
            browsers = Array.Empty<BrowserDto>();
            _emptyRowMessage = UnreadableBrowsersMessage;
        }

        Browsers.Clear();
        foreach (var browser in browsers)
            Browsers.Add(browser);

        var suggestedIndex = browsers.ToList().FindIndex(b => b.IsSuggested);
        _selectedIndex = suggestedIndex >= 0 ? suggestedIndex : (browsers.Count > 0 ? 0 : -1);
        // Announced even if the number is unchanged: the list itself was replaced.
        OnPropertyChanged(nameof(SelectedIndex));

        WarningMessage = browsers.Count == 0 ? _emptyRowMessage : null;
    }

    /// <summary>Launches the selected browser with the (possibly edited) URL. Called on Enter.</summary>
    /// <returns>
    /// False if nothing was launched; <see cref="WarningMessage"/> then says why,
    /// and the view keeps the popup open.
    /// </returns>
    public bool ConfirmSelection()
    {
        if (SelectedIndex < 0)
        {
            WarningMessage = _emptyRowMessage;
            return false;
        }

        if (string.IsNullOrWhiteSpace(EditableUrl))
        {
            WarningMessage = "No link entered.";
            return false;
        }

        // The user may have edited the URL bar (or typed a link, if the app was
        // started without one): parse it again, so the domain recorded in the
        // history matches the URL actually opened.
        var linkToOpen = LinkParser.Parse(EditableUrl, _link?.ClickedAtUtc ?? DateTimeOffset.UtcNow);
        if (linkToOpen is null)
        {
            WarningMessage = "That's not a valid http/https link.";
            return false;
        }

        var chosen = Browsers[SelectedIndex];
        bool launched;
        try
        {
            launched = _recordChoice.Handle(linkToOpen, chosen.Id);
        }
        catch (StorageException)
        {
            WarningMessage = UnreadableBrowsersMessage; // nothing was launched
            return false;
        }

        if (!launched)
            WarningMessage = $"Couldn't launch {chosen.Name}. Is it still installed at its configured path?";

        return launched;
    }
}

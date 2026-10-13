using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the popup: the state the window binds to (URL text, browser
/// list, selected index) and the actions it triggers. It holds no OS or file
/// logic of its own; launching and recording go through
/// <see cref="RecordChoiceCommand"/>.
/// </summary>
public sealed class PopupViewModel : INotifyPropertyChanged
{
    private readonly LinkDto _link;
    private readonly RecordChoiceCommand _recordChoice;

    private string _editableUrl;
    private int _selectedIndex;
    private string? _warningMessage;

    public PopupViewModel(LinkDto link, IReadOnlyList<BrowserDto> browsers, RecordChoiceCommand recordChoice)
    {
        _link = link;
        _recordChoice = recordChoice;
        _editableUrl = link.RawUrl;

        Browsers = new ObservableCollection<BrowserDto>(browsers);

        // Start on the suggested browser; otherwise on the first one, so the
        // arrow keys always have a starting point. -1 = empty list.
        var suggestedIndex = browsers.ToList().FindIndex(b => b.IsSuggested);
        _selectedIndex = suggestedIndex >= 0 ? suggestedIndex : (browsers.Count > 0 ? 0 : -1);

        if (browsers.Count == 0)
            _warningMessage = "No browsers configured.";
    }

    public ObservableCollection<BrowserDto> Browsers { get; }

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

    /// <summary>Launches the selected browser with the (possibly edited) URL. Called on Enter.</summary>
    /// <returns>
    /// False if nothing was launched; <see cref="WarningMessage"/> then says why,
    /// and the view keeps the popup open.
    /// </returns>
    public bool ConfirmSelection()
    {
        if (SelectedIndex < 0)
        {
            WarningMessage = "No browsers configured.";
            return false;
        }

        // The user may have edited the URL bar: parse it again, so the domain
        // recorded in the history matches the URL actually opened.
        var linkToOpen = LinkParser.Parse(EditableUrl, _link.ClickedAtUtc);
        if (linkToOpen is null)
        {
            WarningMessage = "That's not a valid http/https link.";
            return false;
        }

        var chosen = Browsers[SelectedIndex];
        var launched = _recordChoice.Handle(linkToOpen, chosen.Id);

        if (!launched)
            WarningMessage = $"Couldn't launch {chosen.Name}. Is it still installed at its configured path?";

        return launched;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <returns>True if the value actually changed.</returns>
    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}

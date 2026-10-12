using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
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
        set => SetField(ref _selectedIndex,
            Browsers.Count == 0 ? -1 : Math.Clamp(value, 0, Browsers.Count - 1));
    }

    public void MoveSelectionLeft() => SelectedIndex--;
    public void MoveSelectionRight() => SelectedIndex++;

    /// <summary>Launches the selected browser with the (possibly edited) URL. Called on Enter.</summary>
    /// <returns>False if nothing was launched; the view then keeps the popup open.</returns>
    public bool ConfirmSelection()
    {
        if (SelectedIndex < 0)
            return false;

        var chosen = Browsers[SelectedIndex];
        var linkToOpen = _link with { RawUrl = EditableUrl }; // the user may have edited the URL bar
        return _recordChoice.Handle(linkToOpen, chosen.Id);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

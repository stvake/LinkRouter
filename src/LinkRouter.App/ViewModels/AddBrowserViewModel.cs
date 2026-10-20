using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the add-browser dialog: the picked executable, the name to
/// confirm, and, if the executable matches configured browsers, which of them
/// to update. Its two actions save the choice through
/// <see cref="AddBrowsersCommand.AddManually"/>.
/// </summary>
public sealed class AddBrowserViewModel : ViewModelBase
{
    private readonly AddBrowsersCommand _addBrowsers;

    private string _name;
    private ConfiguredBrowserDto? _selectedMatch;

    public AddBrowserViewModel(string executablePath, ManualAddPreviewDto preview, AddBrowsersCommand addBrowsers)
    {
        _addBrowsers = addBrowsers;
        ExecutablePath = executablePath;
        _name = preview.SuggestedName;
        Matches = preview.Matches;
        _selectedMatch = Matches.FirstOrDefault();
    }

    public string ExecutablePath { get; }

    public string Name
    {
        get => _name;
        set
        {
            if (SetField(ref _name, value))
                OnPropertyChanged(nameof(CanConfirm));
        }
    }

    /// <summary>Configured browsers this executable may be; empty = it's a new browser.</summary>
    public IReadOnlyList<ConfiguredBrowserDto> Matches { get; }

    public bool HasMatches => Matches.Count > 0;

    public ConfiguredBrowserDto? SelectedMatch
    {
        get => _selectedMatch;
        set => SetField(ref _selectedMatch, value);
    }

    public bool CanConfirm => !string.IsNullOrWhiteSpace(Name);

    public string AddButtonText => HasMatches ? "Add as separate browser" : "Add";

    /// <summary>Adds the executable as a new browser.</summary>
    public void Add() => _addBrowsers.AddManually(ExecutablePath, Name, browserIdToUpdate: null);

    /// <summary>Updates the selected matching browser with this executable and name.</summary>
    public void Update() => _addBrowsers.AddManually(ExecutablePath, Name, SelectedMatch?.Id);
}

using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the add-browser dialog: the picked executable, the name to
/// confirm, and, if the executable matches configured browsers, which of them
/// to update. An executable that is already configured (same path) can only be
/// updated; one that only shares the file name can also be added separately.
/// Its two actions save the choice through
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
        IsSamePath = preview.IsSamePath;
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

    /// <summary>
    /// The executable is already configured (the one match has the same path):
    /// it can be updated, e.g. renamed, but not added a second time.
    /// </summary>
    public bool IsSamePath { get; }

    /// <summary>The matches only share the file name: update one of them, or add the executable separately.</summary>
    public bool IsSameExecutableName => HasMatches && !IsSamePath;

    /// <summary>Shown when <see cref="IsSamePath"/>; null otherwise.</summary>
    public string? AlreadyConfiguredMessage => IsSamePath
        ? $"This program is already configured as {Matches[0].Name}. Update it (for example with a new name), or cancel."
        : null;

    public ConfiguredBrowserDto? SelectedMatch
    {
        get => _selectedMatch;
        set => SetField(ref _selectedMatch, value);
    }

    public bool CanConfirm => !string.IsNullOrWhiteSpace(Name);

    public string AddButtonText => IsSameExecutableName ? "Add as separate browser" : "Add";

    /// <summary>Adds the executable as a new browser. Not offered when <see cref="IsSamePath"/>.</summary>
    public void Add() => _addBrowsers.AddManually(ExecutablePath, Name, browserIdToUpdate: null);

    /// <summary>Updates the selected matching browser with this executable and name.</summary>
    public void Update() => _addBrowsers.AddManually(ExecutablePath, Name, SelectedMatch?.Id);
}

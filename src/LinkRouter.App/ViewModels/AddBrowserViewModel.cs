using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the add-browser dialog: the picked executable, the name to
/// confirm, and, if the executable matches configured browsers, which of them
/// to update. An executable that is already configured (same path) can't be
/// added again; it is changed with Edit instead. One that only shares the file
/// name can update a match (which keeps its name) or be added separately.
/// Its two actions save the choice through
/// <see cref="AddBrowsersCommand.AddManually"/>.
/// </summary>
public sealed class AddBrowserViewModel : ViewModelBase
{
    private readonly IReadOnlyList<string> _otherNames;
    private readonly AddBrowsersCommand _addBrowsers;

    private string _name;
    private ConfiguredBrowserDto? _selectedMatch;
    private string? _warning;

    /// <param name="otherNames">The names of the configured browsers, to warn about a name one of them already has.</param>
    public AddBrowserViewModel(
        string executablePath,
        ManualAddPreviewDto preview,
        IReadOnlyList<string> otherNames,
        AddBrowsersCommand addBrowsers)
    {
        _otherNames = otherNames;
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
            if (!SetField(ref _name, value))
                return;
            OnPropertyChanged(nameof(CanConfirm));
            OnPropertyChanged(nameof(SameNameWarning));
        }
    }

    /// <summary>Configured browsers this executable may be; empty = it's a new browser.</summary>
    public IReadOnlyList<ConfiguredBrowserDto> Matches { get; }

    public bool HasMatches => Matches.Count > 0;

    /// <summary>
    /// The executable is already configured (the one match has the same path):
    /// it can't be added a second time; the dialog only offers Cancel.
    /// </summary>
    public bool IsSamePath { get; }

    /// <summary>The matches only share the file name: update one of them, or add the executable separately.</summary>
    public bool IsSameExecutableName => HasMatches && !IsSamePath;

    /// <summary>Shown when <see cref="IsSamePath"/>; null otherwise.</summary>
    public string? AlreadyConfiguredMessage => IsSamePath
        ? $"This program is already configured as {Matches[0].Name}. To change it, select it in the list and press Edit."
        : null;

    public ConfiguredBrowserDto? SelectedMatch
    {
        get => _selectedMatch;
        set => SetField(ref _selectedMatch, value);
    }

    /// <summary>A name Core accepts (<see cref="BrowserNameInput"/>), needed for adding.</summary>
    public bool CanConfirm => BrowserNameInput.IsValid(Name);

    /// <summary>
    /// Shown when a configured browser has the same name (ignoring case): after
    /// adding this one, rules couldn't name either of them. Null otherwise, and
    /// when <see cref="IsSamePath"/>: nothing is added then.
    /// </summary>
    public string? SameNameWarning => !IsSamePath && BrowserNameInput.IsTaken(Name, _otherNames)
        ? "Another browser has this name too, so rules can't name either of them."
        : null;

    public string AddButtonText => IsSameExecutableName ? "Add as separate browser" : "Add";

    /// <summary>Shown above the buttons when the choice couldn't be saved. Null = nothing to show.</summary>
    public string? Warning
    {
        get => _warning;
        private set => SetField(ref _warning, value);
    }

    /// <summary>Adds the executable as a new browser. Not offered when <see cref="IsSamePath"/>.</summary>
    /// <returns>Whether it was saved; if not, <see cref="Warning"/> says so and the dialog stays open.</returns>
    public bool Add() => Save(() => _addBrowsers.AddManually(ExecutablePath, Name, browserIdToUpdate: null));

    /// <summary>
    /// Updates the selected matching browser with this executable; it keeps its
    /// name. <see cref="Name"/> is used only if that browser is gone by now, and
    /// the executable is then added as a new browser instead.
    /// </summary>
    /// <returns>Whether it was saved; if not, <see cref="Warning"/> says so and the dialog stays open.</returns>
    public bool Update() => Save(() => _addBrowsers.AddManually(ExecutablePath, Name, SelectedMatch?.Id));

    private bool Save(Action save)
    {
        var saved = SaveAttempt.Run(save);
        Warning = saved ? null : SaveAttempt.FailedMessage;
        return saved;
    }
}

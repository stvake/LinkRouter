using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the edit-browser dialog: a configured browser's name and the
/// program it starts. The rules come from Core: whether a name can be saved or
/// is taken (<see cref="BrowserNameInput"/>), whether another browser already has the
/// chosen program (<see cref="ProgramInUseQuery"/>), and whether saving also
/// changed the rules (<see cref="EditBrowserCommand"/>, ADR-0025).
/// </summary>
public sealed class EditBrowserViewModel : ViewModelBase
{
    private readonly string _browserId;
    private readonly string _originalName;
    private readonly IReadOnlyList<string> _otherNames;
    private readonly bool _hasUnsavedRules;
    private readonly ProgramInUseQuery _programInUse;
    private readonly EditBrowserCommand _editBrowser;

    private string _name;
    private string _executablePath;
    private string? _programConflictMessage;
    private string? _warning;

    /// <param name="otherNames">The names of the other configured browsers, to warn about a name they already have.</param>
    /// <param name="hasUnsavedRules">Whether the settings window has unsaved rule edits, which a rename would replace.</param>
    public EditBrowserViewModel(
        ConfiguredBrowserDto browser,
        IReadOnlyList<string> otherNames,
        bool hasUnsavedRules,
        ProgramInUseQuery programInUse,
        EditBrowserCommand editBrowser)
    {
        _browserId = browser.Id;
        _originalName = browser.Name;
        _otherNames = otherNames;
        _hasUnsavedRules = hasUnsavedRules;
        _programInUse = programInUse;
        _editBrowser = editBrowser;
        _name = browser.Name;
        _executablePath = browser.ExecutablePath;
    }

    public string Name
    {
        get => _name;
        set
        {
            if (!SetField(ref _name, value))
                return;
            OnPropertyChanged(nameof(CanSave));
            OnPropertyChanged(nameof(SameNameWarning));
            OnPropertyChanged(nameof(IsRename));
            OnPropertyChanged(nameof(UnsavedRulesNote));
        }
    }

    /// <summary>The name differs from the browser's current one, also in case only (for the note below).</summary>
    public bool IsRename => Name.Trim() != _originalName;

    /// <summary>
    /// Shown when a rename would replace the settings window's unsaved rule
    /// edits: the rules box then shows the saved rules, with the new name.
    /// Null otherwise.
    /// </summary>
    public string? UnsavedRulesNote => _hasUnsavedRules && IsRename
        ? "Renaming also updates the saved rules that name this browser. If it changes any, your unsaved changes to the rules are lost."
        : null;

    public string ExecutablePath
    {
        get => _executablePath;
        private set => SetField(ref _executablePath, value);
    }

    /// <summary>Shown when another browser already has the chosen program; null otherwise.</summary>
    public string? ProgramConflictMessage
    {
        get => _programConflictMessage;
        private set
        {
            if (SetField(ref _programConflictMessage, value))
                OnPropertyChanged(nameof(CanSave));
        }
    }

    /// <summary>
    /// Shown when another browser has the same name (ignoring case): rules name
    /// browsers by name, so they can't name either of them. Null otherwise.
    /// </summary>
    public string? SameNameWarning => BrowserNameInput.IsTaken(Name, _otherNames)
        ? "Another browser has this name too, so rules can't name either of them."
        : null;

    /// <summary>A name Core accepts, and a program no other browser has.</summary>
    public bool CanSave => BrowserNameInput.IsValid(Name) && ProgramConflictMessage is null;

    /// <summary>
    /// After <see cref="Save"/>: whether the saved rules changed (the browser
    /// was renamed in them), or may have: the rules are saved before the
    /// browser, so a rename that failed may already be in them.
    /// </summary>
    public bool RulesMayHaveChanged { get; private set; }

    /// <summary>Uses another program for this browser; nothing is saved until <see cref="Save"/>.</summary>
    public void ChangeProgram(string executablePath)
    {
        ExecutablePath = executablePath;
        try
        {
            ProgramConflictMessage = _programInUse.Handle(executablePath, _browserId) is { } other
                ? $"This program is already configured as {other.Name}."
                : null;
        }
        catch (StorageException)
        {
            // Can't be checked right now. Core checks it again when saving.
            ProgramConflictMessage = null;
        }
    }

    /// <summary>Shown above the buttons when the change couldn't be saved. Null = nothing to show.</summary>
    public string? Warning
    {
        get => _warning;
        private set => SetField(ref _warning, value);
    }

    /// <returns>
    /// Whether it was saved. If not, <see cref="Warning"/> says why and the
    /// dialog stays open: the data folder couldn't be written to, or (rarely)
    /// another browser got this program meanwhile.
    /// </returns>
    public bool Save()
    {
        var outcome = EditBrowserOutcome.NotSaved;
        if (!SaveAttempt.Run(() => outcome = _editBrowser.Handle(_browserId, Name, ExecutablePath)))
        {
            RulesMayHaveChanged |= IsRename;
            Warning = SaveAttempt.FailedMessage;
            return false;
        }

        RulesMayHaveChanged |= outcome == EditBrowserOutcome.SavedAndRulesRenamed;
        Warning = outcome == EditBrowserOutcome.NotSaved
            ? "Couldn't save: another browser has this program now, or this browser was removed."
            : null;
        return outcome != EditBrowserOutcome.NotSaved;
    }
}

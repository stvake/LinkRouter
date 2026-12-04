using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the edit-browser dialog: a configured browser's name and the
/// program it starts. A program that another browser already has can't be
/// saved (the same program is never configured twice). Save goes through
/// <see cref="EditBrowserCommand"/>, which also renames the browser in the
/// saved rules (ADR-0025).
/// </summary>
public sealed class EditBrowserViewModel : ViewModelBase
{
    private readonly string _browserId;
    private readonly string _originalName;
    private readonly IReadOnlyList<string> _otherNames;
    private readonly bool _hasUnsavedRules;
    private readonly PreviewManualAddQuery _previewManualAdd;
    private readonly EditBrowserCommand _editBrowser;

    private string _name;
    private string _executablePath;
    private string? _programConflictMessage;

    /// <param name="otherNames">The names of the other configured browsers, to warn about a name they already have.</param>
    /// <param name="hasUnsavedRules">Whether the settings window has unsaved rule edits, which a rename would replace.</param>
    public EditBrowserViewModel(
        ConfiguredBrowserDto browser,
        IReadOnlyList<string> otherNames,
        bool hasUnsavedRules,
        PreviewManualAddQuery previewManualAdd,
        EditBrowserCommand editBrowser)
    {
        _browserId = browser.Id;
        _originalName = browser.Name;
        _otherNames = otherNames;
        _hasUnsavedRules = hasUnsavedRules;
        _previewManualAdd = previewManualAdd;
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

    /// <summary>The name differs from the browser's current one, also in case only.</summary>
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
    public string? SameNameWarning =>
        _otherNames.Any(n => string.Equals(n, Name.Trim(), StringComparison.OrdinalIgnoreCase))
            ? "Another browser has this name too, so rules can't name either of them."
            : null;

    /// <summary>A name is needed, without <c>"</c> (rules write names in quotes), and a program no other browser has.</summary>
    public bool CanSave => !string.IsNullOrWhiteSpace(Name) && !Name.Contains('"') && ProgramConflictMessage is null;

    /// <summary>Uses another program for this browser; nothing is saved until <see cref="Save"/>.</summary>
    public void ChangeProgram(string executablePath)
    {
        ExecutablePath = executablePath;

        // The same query as adding by hand: is this path already configured, and as which browser?
        var preview = _previewManualAdd.Handle(executablePath);
        ProgramConflictMessage = preview.IsSamePath && preview.Matches[0].Id != _browserId
            ? $"This program is already configured as {preview.Matches[0].Name}."
            : null;
    }

    /// <returns>Whether it was saved (false if the program meanwhile belongs to another browser).</returns>
    public bool Save() => _editBrowser.Handle(_browserId, Name, ExecutablePath);
}

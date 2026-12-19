using LinkRouter.Core.Application;
using LinkRouter.Core.Application.UseCases.Rules;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// The settings window's "Rules" section. Unlike the other sections, the rules
/// are edited as text and saved with a button; unsaved edits are lost when the
/// window closes.
/// </summary>
public sealed class RulesSectionViewModel : ViewModelBase
{
    private readonly GetRulesQuery _getRules;
    private readonly SaveRulesCommand _saveRules;

    private string _rulesText = "";
    private string _savedRulesText = "";
    private bool _canEdit;
    private string? _warning;

    public RulesSectionViewModel(GetRulesQuery getRules, SaveRulesCommand saveRules)
    {
        _getRules = getRules;
        _saveRules = saveRules;

        Reload();
    }

    /// <summary>The rules as they are being edited; stored only by <see cref="Save"/>.</summary>
    public string RulesText
    {
        get => _rulesText;
        set
        {
            if (SetField(ref _rulesText, value))
                OnPropertyChanged(nameof(HasUnsavedRules));
        }
    }

    /// <summary>
    /// False when the stored rules couldn't be read: the box is then empty and
    /// disabled, since saving its text would replace rules the user can't see.
    /// </summary>
    public bool CanEdit
    {
        get => _canEdit;
        private set => SetField(ref _canEdit, value);
    }

    /// <summary>The text differs from what is stored; only then can it be saved.</summary>
    public bool HasUnsavedRules => RulesText != _savedRulesText;

    /// <summary>Shown under the Save button when the rules couldn't be saved or read. Null = nothing to show.</summary>
    public string? Warning
    {
        get => _warning;
        private set => SetField(ref _warning, value);
    }

    /// <summary>
    /// Saves the rules as written; lines that aren't valid rules are kept but
    /// ignored. If that fails, the edits stay in the box, to be saved again.
    /// </summary>
    public void Save()
    {
        if (!SaveAttempt.Run(() => _saveRules.Handle(RulesText)))
        {
            Warning = SaveAttempt.FailedMessage;
            return;
        }

        Reload();
    }

    /// <summary>
    /// Shows the stored rules, replacing unsaved edits; also after a rename
    /// changed them (<see cref="SettingsViewModel.ReloadAfterEdit"/>).
    /// </summary>
    public void Reload()
    {
        try
        {
            _savedRulesText = _getRules.Handle();
            CanEdit = true;
            Warning = null;
        }
        catch (StorageException)
        {
            _savedRulesText = "";
            CanEdit = false;
            Warning = "Couldn't read the rules, so they can't be edited now. Close the settings and open them again.";
        }

        RulesText = _savedRulesText;
        OnPropertyChanged(nameof(HasUnsavedRules)); // also when the text itself didn't change
    }
}

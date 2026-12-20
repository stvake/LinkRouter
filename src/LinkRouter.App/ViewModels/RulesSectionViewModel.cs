using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Rules;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// The settings window's "Rules" section. Unlike the other sections, the rules
/// are edited as text and saved with a button; unsaved edits are lost when the
/// window closes.
/// </summary>
public sealed class RulesSectionViewModel : ViewModelBase
{
    private const int ProblemsShown = 5;

    private readonly GetRulesQuery _getRules;
    private readonly SaveRulesCommand _saveRules;
    private readonly CheckRulesQuery _checkRules;

    private string _rulesText = "";
    private string _savedRulesText = "";
    private bool _canEdit;
    private string? _warning;
    private string? _problems;

    public RulesSectionViewModel(GetRulesQuery getRules, SaveRulesCommand saveRules, CheckRulesQuery checkRules)
    {
        _getRules = getRules;
        _saveRules = saveRules;
        _checkRules = checkRules;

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
    /// Which of the saved rules are ignored, and why. Not updated while typing:
    /// a half-written rule is always wrong. Null = nothing to show.
    /// </summary>
    public string? Problems
    {
        get => _problems;
        private set => SetField(ref _problems, value);
    }

    /// <summary>
    /// Saves the rules as written; lines that aren't valid rules are kept but
    /// ignored, and <see cref="Problems"/> lists them. If saving fails, the
    /// edits stay in the box, to be saved again.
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
        CheckSavedRules();
    }

    /// <summary>Checks the saved rules again, e.g. after the browsers they name have changed.</summary>
    public void CheckSavedRules() => Problems = Describe(_checkRules.Handle(_savedRulesText));

    /// <summary>One line per problem; only the first ones if there are many.</summary>
    private static string? Describe(IReadOnlyList<RuleProblemDto> problems)
    {
        if (problems.Count == 0)
            return null;

        var lines = new List<string> { problems.Count == 1 ? "1 rule is ignored:" : $"{problems.Count} rules are ignored:" };
        foreach (var problem in problems.Take(ProblemsShown))
        {
            var place = problem.Column is null ? $"Line {problem.Line}" : $"Line {problem.Line}, column {problem.Column}";
            lines.Add($"{place}: {problem.Message}");
        }
        if (problems.Count > ProblemsShown)
            lines.Add($"and {problems.Count - ProblemsShown} more");

        return string.Join("\n", lines);
    }
}

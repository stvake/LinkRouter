namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Loads and saves the user's pre-selection rules as text (ADR-0021), kept as written,
/// comments and order included. Parsing it is Core's job
/// (<see cref="LinkRouter.Core.Domain.Rules.RuleParser"/>).
/// </summary>
public interface IRuleStore
{
    /// <returns>
    /// The rules text; empty if there are no rules. Never empty because it
    /// couldn't be read: a caller may save a changed text over it.
    /// </returns>
    /// <exception cref="StorageException">The rules can't be read right now (ADR-0032).</exception>
    string LoadRulesText();

    /// <summary>Replaces the stored rules with this text, as it is.</summary>
    /// <exception cref="StorageException">The rules can't be saved right now; the stored ones are unchanged.</exception>
    void SaveRulesText(string text);
}

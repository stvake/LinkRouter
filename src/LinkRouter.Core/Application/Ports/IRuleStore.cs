namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Loads the user's pre-selection rules as text (ADR-0021), kept as written,
/// comments and order included. Parsing it is Core's job
/// (<see cref="LinkRouter.Core.Domain.Rules.RuleParser"/>).
/// </summary>
public interface IRuleStore
{
    /// <returns>The rules text; empty if there are no rules.</returns>
    string LoadRulesText();
}

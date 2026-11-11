using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Rules;

/// <summary>
/// Command (CQS): saves the user's rules as written. Lines that aren't valid
/// rules are kept, so nothing the user typed is lost; they are skipped when a
/// link is opened (ADR-0021).
/// </summary>
public sealed class SaveRulesCommand
{
    private readonly IRuleStore _rules;

    public SaveRulesCommand(IRuleStore rules)
    {
        _rules = rules;
    }

    public void Handle(string text) => _rules.SaveRulesText(text);
}

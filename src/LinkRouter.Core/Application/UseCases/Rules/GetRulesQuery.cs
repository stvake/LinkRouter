using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Rules;

/// <summary>
/// Query (CQS): the user's rules as written, for editing in the settings
/// window. No side effects.
/// </summary>
public sealed class GetRulesQuery
{
    private readonly IRuleStore _rules;

    public GetRulesQuery(IRuleStore rules)
    {
        _rules = rules;
    }

    public string Handle() => _rules.LoadRulesText();
}

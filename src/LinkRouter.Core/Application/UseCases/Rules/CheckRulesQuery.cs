using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;

namespace LinkRouter.Core.Application.UseCases.Rules;

/// <summary>
/// Query (CQS): which lines of the rules are ignored when a link is opened, and
/// why (<see cref="RuleChecker"/>). For the settings window only; opening a link
/// doesn't ask. No side effects.
/// </summary>
public sealed class CheckRulesQuery
{
    private readonly IBrowserRepository _browsers;

    public CheckRulesQuery(IBrowserRepository browsers)
    {
        _browsers = browsers;
    }

    /// <param name="rulesText">The rules to check.</param>
    /// <returns>The problems, in the order of the lines; empty if every rule can be applied.</returns>
    public IReadOnlyList<RuleProblemDto> Handle(string rulesText) =>
        RuleChecker.Check(rulesText, ConfiguredBrowsers())
            .Select(p => new RuleProblemDto(p.Line, p.Column, p.Message))
            .ToList();

    /// <returns>Null if the list can't be read right now: the names can't be checked then, but the syntax still can.</returns>
    private IReadOnlyList<Browser>? ConfiguredBrowsers()
    {
        try
        {
            return _browsers.GetAll();
        }
        catch (StorageException)
        {
            return null;
        }
    }
}

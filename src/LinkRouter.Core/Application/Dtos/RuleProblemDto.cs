namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// Why a line of the rules is ignored, as the settings window shows it. No
/// behaviour, only data.
/// </summary>
public sealed record RuleProblemDto(
    int Line,       // counted from 1
    int? Column,    // counted from 1; null if the problem is the rule as a whole, e.g. an unknown browser
    string Message
);

namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// A rule line that can't be parsed. The message says what is wrong, and
/// <see cref="Column"/> where, counted from 1; the settings window shows both.
/// </summary>
public sealed class RuleSyntaxException : Exception
{
    public RuleSyntaxException(int index, string message) : base(message)
    {
        Column = index + 1;
    }

    public int Column { get; }
}

namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// A rule line that can't be parsed. <see cref="Column"/> is where the problem
/// is, counted from 1, so it can be shown to the user.
/// </summary>
public sealed class RuleSyntaxException : Exception
{
    public RuleSyntaxException(int index, string message) : base($"Column {index + 1}: {message}")
    {
        Column = index + 1;
    }

    public int Column { get; }
}

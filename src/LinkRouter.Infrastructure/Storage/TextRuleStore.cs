using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IRuleStore"/>: the rules as plain text in
/// <c>rules.txt</c>, one rule per line, exactly as the user wrote them
/// (ADR-0021). Edited in the settings window, or by hand. A file that can't be
/// read or written is reported (<see cref="StorageErrors"/>): taking it for
/// "no rules" would let the settings window save over it.
/// </summary>
public sealed class TextRuleStore : IRuleStore
{
    private readonly string _filePath;

    public TextRuleStore(string dataDirectory)
    {
        _filePath = Path.Combine(dataDirectory, "rules.txt");
    }

    // No file = no rules.
    public string LoadRulesText() =>
        StorageErrors.Wrap(_filePath, () => File.Exists(_filePath) ? File.ReadAllText(_filePath) : "");

    // Never left half-written (ADR-0015).
    public void SaveRulesText(string text) =>
        StorageErrors.Wrap(_filePath, () => SafeFile.WriteAllTextAtomically(_filePath, text));
}

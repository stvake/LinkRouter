using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Adapter for <see cref="IRuleStore"/>: the rules as plain text in
/// <c>rules.txt</c>, one rule per line, exactly as the user wrote them
/// (ADR-0021). Edited in the settings window, or by hand.
/// </summary>
public sealed class TextRuleStore : IRuleStore
{
    private readonly string _dataDirectory;
    private readonly string _filePath;

    public TextRuleStore(string dataDirectory)
    {
        _dataDirectory = dataDirectory;
        _filePath = Path.Combine(dataDirectory, "rules.txt");
    }

    public string LoadRulesText()
    {
        // No file = no rules. A file that can't be read (e.g. locked by an
        // editor) also counts as no rules: links must still open (ADR-0015).
        try
        {
            return File.Exists(_filePath) ? File.ReadAllText(_filePath) : "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    public void SaveRulesText(string text)
    {
        Directory.CreateDirectory(_dataDirectory);
        SafeFile.WriteAllTextAtomically(_filePath, text); // never left half-written (ADR-0015)
    }
}

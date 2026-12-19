using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>Rules text set by the test instead of a file; none by default.</summary>
public sealed class FakeRuleStore : IRuleStore
{
    public string Text { get; set; } = "";

    /// <summary>Rules that can't be saved, e.g. the file is in use: saving throws, like the real store.</summary>
    public bool FailSaves { get; set; }

    public string LoadRulesText() => Text;

    public void SaveRulesText(string text)
    {
        if (FailSaves)
            throw new IOException("The rules can't be saved.");
        Text = text;
    }
}

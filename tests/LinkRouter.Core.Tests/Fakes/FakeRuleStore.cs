using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>Rules text set by the test instead of a file; none by default.</summary>
public sealed class FakeRuleStore : IRuleStore
{
    public string Text { get; set; } = "";

    public string LoadRulesText() => Text;

    public void SaveRulesText(string text) => Text = text;
}

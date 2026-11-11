using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>
/// Extracts nothing: returns the icon path the test chose for each browser id
/// (null for ids it has none for) and remembers which browsers were asked for.
/// </summary>
public sealed class FakeIconExtractor : IIconExtractor
{
    public Dictionary<string, string> IconPathsById { get; } = new();
    public List<string> RequestedIds { get; } = new();

    public string? ExtractIcon(Browser browser)
    {
        RequestedIds.Add(browser.Id);
        return IconPathsById.GetValueOrDefault(browser.Id);
    }
}

using LinkRouter.Core.Application.UseCases;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests the settings window's exclude-list query and command through fakes.
/// </summary>
public class ExcludedDomainsTests
{
    [Fact]
    public void ListExcludedDomains_IsSortedAlphabetically()
    {
        var preferences = new FakePreferenceStore { Excluded = { "youtube.com", "github.com", "reddit.com" } };

        var result = new ListExcludedDomainsQuery(preferences).Handle();

        Assert.Equal(new[] { "github.com", "reddit.com", "youtube.com" }, result);
    }

    [Fact]
    public void SetDomainExcluded_AddsAndRemoves()
    {
        var preferences = new FakePreferenceStore();
        var command = new SetDomainExcludedCommand(preferences);

        command.Handle("youtube.com", excluded: true);
        command.Handle("github.com", excluded: true);
        command.Handle("youtube.com", excluded: false);

        Assert.Equal(new[] { "github.com" }, preferences.Excluded);
    }
}

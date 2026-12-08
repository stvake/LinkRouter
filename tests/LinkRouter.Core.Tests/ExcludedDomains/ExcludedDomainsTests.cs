using LinkRouter.Core.Application.UseCases.ExcludedDomains;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.ExcludedDomains;

/// <summary>
/// Tests the settings window's exclude-list query through fakes.
/// </summary>
public class ExcludedDomainsTests
{
    [Fact]
    public void ListExcludedDomains_IsSortedAlphabetically()
    {
        var excludedDomains = new FakeExcludedDomainsStore { Excluded = { "youtube.com", "github.com", "reddit.com" } };

        var result = new ListExcludedDomainsQuery(excludedDomains).Handle();

        Assert.Equal(new[] { "github.com", "reddit.com", "youtube.com" }, result);
    }
}

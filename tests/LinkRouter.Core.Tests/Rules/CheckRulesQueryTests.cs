using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Rules;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Rules;

/// <summary>Tests that the query checks against the configured browsers. The checks themselves are covered by RuleCheckerTests.</summary>
public class CheckRulesQueryTests
{
    private const string Rules = "host(a) -> \"Firefox\"\nhost(b) -> \"Opera\"\nhost(c)";

    private static readonly Browser Firefox = new("firefox", "Firefox", "/fake/mozilla/firefox.exe", null);

    [Fact]
    public void NamesAreCheckedAgainstTheConfiguredBrowsers()
    {
        var query = new CheckRulesQuery(new FakeBrowserRepository { Browsers = { Firefox } });

        Assert.Equal(
            new[]
            {
                new RuleProblemDto(2, null, "no browser is called \"Opera\""),
                new RuleProblemDto(3, 8, "expected \"->\""),
            },
            query.Handle(Rules));
    }

    [Fact]
    public void BrowserListCantBeRead_TheSyntaxIsStillChecked()
    {
        var query = new CheckRulesQuery(new FakeBrowserRepository { FailLoads = true });

        Assert.Equal(new[] { new RuleProblemDto(3, 8, "expected \"->\"") }, query.Handle(Rules));
    }
}

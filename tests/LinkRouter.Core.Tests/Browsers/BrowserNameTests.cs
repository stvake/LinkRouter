using LinkRouter.Core.Domain.Browsers;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

public class BrowserNameTests
{
    [Theory]
    [InlineData("Firefox", true)]
    [InlineData("Google Chrome (work)", true)]  // spaces and other characters are fine
    [InlineData("   ", false)]                   // blank
    [InlineData("Tor \"Browser\"", false)]       // rules write names in quotes
    public void IsValid_NotBlank_AndWithoutQuotes(string name, bool expected)
    {
        Assert.Equal(expected, BrowserName.IsValid(name));
    }

    [Theory]
    [InlineData("Firefox", "Firefox")]
    [InlineData("  Work  ", "Work")]                // surrounding spaces dropped
    [InlineData("Tor \"Browser\"", "Tor Browser")]  // rules write names in quotes, so " can't be part of one
    [InlineData("   ", "thorium")]                  // blank: the file name
    [InlineData("\"\"", "thorium")]                 // nothing left after removing ": the file name
    public void Clean_RemovesQuotesAndSpaces_OrFallsBackToTheFileName(string name, string expected)
    {
        Assert.Equal(expected, BrowserName.Clean(name, "/fake/thorium/thorium.exe"));
    }

    [Theory]
    [InlineData("Firefox", true)]
    [InlineData("  firefox ", true)]      // rules ignore case, and the name is saved without the spaces
    [InlineData("Firefox (2)", false)]
    public void IsTaken_AnotherBrowserHasTheName(string name, bool expected)
    {
        Assert.Equal(expected, BrowserName.IsTaken(name, new[] { "Google Chrome", "Firefox" }));
    }

    [Theory]
    [InlineData(new[] { "Google Chrome" }, "Firefox")]           // free: the name itself
    [InlineData(new[] { "firefox" }, "Firefox (2)")]             // taken: the first free number
    [InlineData(new[] { "Firefox", "Firefox (2)" }, "Firefox (3)")]
    public void Unique_IsTheName_OrTheNameWithTheFirstFreeNumber(string[] otherNames, string expected)
    {
        Assert.Equal(expected, BrowserName.Unique("Firefox", otherNames));
    }
}

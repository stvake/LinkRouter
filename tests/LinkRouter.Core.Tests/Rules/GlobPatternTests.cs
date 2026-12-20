using LinkRouter.Core.Domain.Rules;
using Xunit;

namespace LinkRouter.Core.Tests.Rules;

/// <summary>
/// Tests the "*" patterns of host(...) and path(...).
/// </summary>
public class GlobPatternTests
{
    [Theory]
    [InlineData("*youtu*be*", "youtube.com")]
    [InlineData("*youtu*be*", "m.youtube.com")]
    [InlineData("*youtu*be*", "youtu.be")]
    [InlineData("*.reddit.com", "old.reddit.com")]
    [InlineData("/my-org/*", "/my-org/repo/issues")] // "*" also stands for "/"
    [InlineData("github.com", "GitHub.com")]         // case is ignored
    [InlineData("/My-Org/*", "/my-org/repo")]
    [InlineData("c++.example", "c++.example")]       // regex characters stand for themselves
    [InlineData("*", "")]                            // "*" can stand for nothing
    [InlineData("/my-org/*", "/my-org/a\nb")]        // "*" also stands for a line break ("%0A" in the link)
    public void Pattern_Matches(string pattern, string value)
    {
        Assert.True(GlobPattern.IsMatch(pattern, value));
    }

    [Theory]
    [InlineData("youtu", "youtube.com")]             // the whole value must match
    [InlineData("github.com", "gist.github.com")]
    [InlineData("*.reddit.com", "reddit.com")]       // "*." needs something before the dot
    [InlineData("a.b", "axb")]                       // "." is a dot, not "any character"
    [InlineData("/my-org/*", "/other/my-org/repo")]
    public void Pattern_DoesNotMatch(string pattern, string value)
    {
        Assert.False(GlobPattern.IsMatch(pattern, value));
    }
}

using LinkRouter.Core.Application;
using Xunit;

namespace LinkRouter.Core.Tests;

/// <summary>
/// Tests for the pure URL parser.
/// </summary>
public class LinkParserTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void HttpsUrl_IsParsed()
    {
        var link = LinkParser.Parse("https://github.com/foo?tab=1", Now);

        Assert.NotNull(link);
        Assert.Equal("https://github.com/foo?tab=1", link.RawUrl);
        Assert.Equal("github.com", link.Domain);
        Assert.Equal(Now, link.ClickedAtUtc);
    }

    [Fact]
    public void HttpUrl_IsParsed()
    {
        var link = LinkParser.Parse("http://example.com", Now);

        Assert.Equal("example.com", link?.Domain);
    }

    [Theory]
    [InlineData("https://www.github.com/foo", "github.com")]     // leading "www." is dropped
    [InlineData("https://WWW.GitHub.COM/", "github.com")]        // lowercase
    [InlineData("https://m.youtube.com/", "m.youtube.com")]      // other sub-domains are kept
    [InlineData("https://wwwexample.com/", "wwwexample.com")]    // only "www." with the dot
    [InlineData("https://github.com:8080/", "github.com")]       // the port isn't part of the domain
    [InlineData("https://приклад.укр/a", "приклад.укр")]         // an international domain, in both spellings
    [InlineData("https://xn--80aikifvh.xn--j1amh/a", "приклад.укр")]
    public void Domain_IsNormalizedHost(string url, string expectedDomain)
    {
        var link = LinkParser.Parse(url, Now);

        Assert.Equal(expectedDomain, link?.Domain);
    }

    [Theory]
    [InlineData("https://github.com/My-Org/repo?tab=1#top", "/My-Org/repo")]           // no query or fragment; case kept
    [InlineData("https://github.com", "/")]                                             // no path
    [InlineData("https://uk.wikipedia.org/wiki/%D0%9A%D0%B8%D1%97%D0%B2", "/wiki/Київ")] // %-escapes decoded
    [InlineData("https://example.com/a%20b/", "/a b/")]
    public void Path_IsTheDecodedPath_WithoutQueryOrFragment(string url, string expectedPath)
    {
        var link = LinkParser.Parse(url, Now);

        Assert.Equal(expectedPath, link?.Path);
    }

    [Fact]
    public void SurroundingWhitespace_IsIgnored()
    {
        var link = LinkParser.Parse("  https://github.com/  ", Now);

        Assert.Equal("https://github.com/", link?.RawUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("github.com")]               // no scheme
    [InlineData("ftp://example.com/file")]   // other scheme
    [InlineData("file:///C:/Windows")]
    [InlineData("mailto:someone@example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData(@"C:\Windows\notepad.exe")]  // a file path
    [InlineData("/usr/bin/firefox")]
    [InlineData("--new-window")]             // would reach the browser as a flag
    [InlineData("-https://example.com")]
    public void NonHttpInput_ReturnsNull(string? text)
    {
        Assert.Null(LinkParser.Parse(text, Now));
    }

    // ---- ParseDomain (a site the user typed, e.g. for the exclude list) ----

    [Theory]
    [InlineData("youtube.com", "youtube.com")]
    [InlineData("www.YouTube.com", "youtube.com")]                    // normalized like a clicked link
    [InlineData("  m.youtube.com  ", "m.youtube.com")]                // sub-domains are kept
    [InlineData("youtube.com/watch?v=1", "youtube.com")]              // a path is ignored
    [InlineData("https://www.youtube.com/watch?v=1", "youtube.com")]  // a whole link works too
    [InlineData("xn--80aikifvh.xn--j1amh", "приклад.укр")]            // the same as the readable spelling
    public void ParseDomain_AcceptsADomainOrALink(string text, string expectedDomain)
    {
        Assert.Equal(expectedDomain, LinkParser.ParseDomain(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a site")]           // spaces
    [InlineData("ftp://example.com")]    // another scheme
    [InlineData("www.")]                 // nothing left after dropping "www."
    public void ParseDomain_NotASite_ReturnsNull(string? text)
    {
        Assert.Null(LinkParser.ParseDomain(text));
    }
}

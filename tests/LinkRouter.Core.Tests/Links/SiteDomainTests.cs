using LinkRouter.Core.Domain.Links;
using Xunit;

namespace LinkRouter.Core.Tests.Links;

public class SiteDomainTests
{
    [Theory]
    [InlineData("github.com", "github.com")]
    [InlineData("WWW.GitHub.com", "github.com")]
    [InlineData("m.youtube.com", "m.youtube.com")]      // other sub-domains are kept
    [InlineData("wwwexample.com", "wwwexample.com")]    // only "www." with the dot
    [InlineData("www.", "")]
    public void Normalize_IsLowercase_WithoutWww(string host, string expected)
    {
        Assert.Equal(expected, SiteDomain.Normalize(host));
    }

    [Theory]
    [InlineData("приклад.укр", "приклад.укр")]
    [InlineData("ПРИКЛАД.УКР", "приклад.укр")]
    [InlineData("xn--80aikifvh.xn--j1amh", "приклад.укр")]
    [InlineData("www.XN--80AIKIFVH.xn--j1amh", "приклад.укр")]
    [InlineData("shop.xn--mnchen-3ya.de", "shop.münchen.de")]
    public void Normalize_BothSpellingsOfAnInternationalDomain_AreTheSame(string host, string expected)
    {
        Assert.Equal(expected, SiteDomain.Normalize(host));
    }

    [Theory]
    [InlineData("xn--zzzzzzzz99.com", "xn--zzzzzzzz99.com")] // not valid Punycode
    [InlineData("xn--*", "xn--*")]                           // a pattern in a rule
    [InlineData("*.xn--j1amh", "*.укр")]                     // only the part that can be converted
    public void Normalize_WhatCantBeConverted_IsKept(string host, string expected)
    {
        Assert.Equal(expected, SiteDomain.Normalize(host));
    }
}

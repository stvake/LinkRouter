using System.Globalization;

namespace LinkRouter.Core.Domain.Links;

/// <summary>
/// The one form in which a site's domain is compared: in the history, on the
/// exclude list and in rules' <c>host(…)</c> patterns. Lowercase, without a
/// leading <c>www.</c>, and in readable letters: an international domain has
/// two spellings, <c>приклад.укр</c> and <c>xn--80aikifvh.xn--j1amh</c>
/// (Punycode), and links use either. Other sub-domains are kept.
/// Pure: no I/O.
/// </summary>
public static class SiteDomain
{
    private const string WwwPrefix = "www.";
    private const string PunycodePrefix = "xn--";

    private static readonly IdnMapping Idn = new();

    /// <param name="host">A link's host, or a pattern for one (<c>*</c> is kept as it is).</param>
    /// <returns>The normalized domain; empty for <c>www.</c> alone.</returns>
    public static string Normalize(string host)
    {
        var domain = host.ToLowerInvariant();
        if (domain.StartsWith(WwwPrefix, StringComparison.Ordinal))
            domain = domain[WwwPrefix.Length..];

        // Part by part: a part that can't be converted doesn't affect the others.
        return domain.Contains(PunycodePrefix, StringComparison.Ordinal)
            ? string.Join('.', domain.Split('.').Select(InReadableLetters))
            : domain;
    }

    /// <summary>One part of a domain (between the dots), converted from Punycode if it is valid Punycode.</summary>
    private static string InReadableLetters(string part)
    {
        if (!part.StartsWith(PunycodePrefix, StringComparison.Ordinal))
            return part;

        try
        {
            return Idn.GetUnicode(part);
        }
        catch (ArgumentException)
        {
            return part; // not valid Punycode, e.g. a pattern like "xn--*"
        }
    }
}

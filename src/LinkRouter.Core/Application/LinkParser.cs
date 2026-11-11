using LinkRouter.Core.Application.Dtos;

namespace LinkRouter.Core.Application;

/// <summary>
/// Turns text (the clicked link, or the URL bar after editing) into a
/// <see cref="LinkDto"/>. Pure.
/// The one place a <see cref="LinkDto"/> is created, so its domain and path
/// always match its URL.
/// </summary>
public static class LinkParser
{
    /// <param name="text">The URL as given; surrounding whitespace is ignored.</param>
    /// <param name="clickedAtUtc">When the link was clicked.</param>
    /// <returns>
    /// The link, or null if the text isn't an absolute <c>http</c>/<c>https</c>
    /// URL with a host. Everything else is rejected: other schemes
    /// (<c>file:</c>, <c>mailto:</c>, <c>javascript:</c>), file paths, and text
    /// starting with <c>-</c>, which a browser would read as a command-line flag.
    /// </returns>
    public static LinkDto? Parse(string? text, DateTimeOffset clickedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var rawUrl = text.Trim();
        var uri = ParseHttpUri(rawUrl);

        return uri is null ? null : new LinkDto(rawUrl, NormalizeDomain(uri.Host), DecodedPath(uri), clickedAtUtc);
    }

    /// <summary>
    /// The domain of a site the user typed, e.g. for the exclude list. Accepts a
    /// bare domain (<c>youtube.com</c>, <c>www.YouTube.com</c>), optionally with
    /// a path, or a whole http/https link. The domain is normalized exactly as
    /// a clicked link's is, so the two always compare equal.
    /// </summary>
    /// <returns>The normalized domain, or null if the text isn't a site.</returns>
    public static string? ParseDomain(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var trimmed = text.Trim();

        // A whole link; otherwise a bare domain, which gets a scheme so that it
        // parses as a link too. Text with another scheme ("ftp://...") is rejected.
        var uri = ParseHttpUri(trimmed)
                  ?? (trimmed.Contains("://") ? null : ParseHttpUri("http://" + trimmed));
        if (uri is null)
            return null;

        // "www." alone normalizes to nothing.
        var domain = NormalizeDomain(uri.Host);
        return domain.Length == 0 ? null : domain;
    }

    /// <summary>
    /// The text as an absolute <c>http</c>/<c>https</c> URI with a host, or
    /// null if it isn't one. Expects text that is already trimmed.
    /// </summary>
    private static Uri? ParseHttpUri(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri))
            return null;

        // Uri.Scheme is always lowercase, so "HTTPS://..." passes too.
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return null;

        return string.IsNullOrEmpty(uri.Host) ? null : uri;
    }

    /// <summary>
    /// The path without the query or fragment, with %-escapes decoded, so that
    /// rules can be written as the path reads ("/wiki/Київ", not
    /// "/wiki/%D0%9A..."). A link without a path has "/".
    /// </summary>
    private static string DecodedPath(Uri uri) => Uri.UnescapeDataString(uri.AbsolutePath);

    /// <summary>Lowercase, without a leading "www." (sub-domains are otherwise kept).</summary>
    private static string NormalizeDomain(string host)
    {
        var domain = host.ToLowerInvariant();
        return domain.StartsWith("www.") ? domain["www.".Length..] : domain;
    }
}

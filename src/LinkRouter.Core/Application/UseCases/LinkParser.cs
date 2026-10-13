using LinkRouter.Core.Application.Dtos;

namespace LinkRouter.Core.Application.UseCases;

/// <summary>
/// Turns text (the clicked link, or the URL bar after editing) into a
/// <see cref="LinkDto"/>. Pure.
/// The one place a <see cref="LinkDto"/> is created, so its domain always
/// matches its URL.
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

        if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri))
            return null;

        // Uri.Scheme is always lowercase, so "HTTPS://..." passes too.
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return null;

        if (string.IsNullOrEmpty(uri.Host))
            return null;

        return new LinkDto(rawUrl, NormalizeDomain(uri.Host), clickedAtUtc);
    }

    /// <summary>Lowercase, without a leading "www." (sub-domains are otherwise kept).</summary>
    private static string NormalizeDomain(string host)
    {
        var domain = host.ToLowerInvariant();
        return domain.StartsWith("www.") ? domain["www.".Length..] : domain;
    }
}

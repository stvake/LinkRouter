using System.Text.RegularExpressions;

namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// Matching for the patterns in <c>host(…)</c> and <c>path(…)</c>: <c>*</c>
/// stands for any characters (dots and <c>/</c> included) or none; everything
/// else stands for itself. Case is ignored, and the whole value must match:
/// <c>youtu</c> doesn't match <c>youtube.com</c>, <c>*youtu*be*</c> does.
/// </summary>
public static class GlobPattern
{
    public static bool IsMatch(string pattern, string value)
    {
        // Escape every character a regex would treat specially (".", "+", ...),
        // then turn the escaped "*" back into "any characters". \A and \z anchor
        // the match to the whole value. Singleline makes "." match a line break
        // too: a decoded path can contain one ("%0A").
        var regex = @"\A" + Regex.Escape(pattern).Replace(@"\*", ".*") + @"\z";
        return Regex.IsMatch(value, regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
    }
}

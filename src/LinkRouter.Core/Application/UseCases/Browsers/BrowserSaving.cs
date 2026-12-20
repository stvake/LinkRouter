using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Taking a browser's icon and saving the browser, the step that detection and
/// adding by hand share, so a browser gets its icon the same way however it is
/// added (ADR-0014, ADR-0034). The icon is taken here, once, so a click never
/// pays for it. If there is none, the browser is saved without an icon and the
/// popup shows its name.
/// </summary>
internal static class BrowserSaving
{
    public static void AddWithIcon(this IBrowserRepository browsers, Browser browser, IIconExtractor iconExtractor) =>
        browsers.Add(WithIcon(browser, iconExtractor));

    /// <summary>
    /// The icon is taken again for an update too: the path may point to a newer
    /// version of the browser, whose icon may have changed.
    /// </summary>
    public static void ReplaceWithIcon(this IBrowserRepository browsers, Browser browser, IIconExtractor iconExtractor) =>
        browsers.Replace(WithIcon(browser, iconExtractor));

    // Records are immutable, so "with" makes a copy with IconPath set.
    private static Browser WithIcon(Browser browser, IIconExtractor iconExtractor) =>
        browser with { IconPath = iconExtractor.ExtractIcon(browser) };
}

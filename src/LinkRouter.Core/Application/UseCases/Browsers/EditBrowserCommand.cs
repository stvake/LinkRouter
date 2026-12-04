using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): changes a configured browser's name and program. It keeps
/// its id (so its history, ADR-0017) and its place in the list. Changing the
/// program is meant for a browser whose new program can't be matched by file
/// name, e.g. after it was installed another way (<c>/usr/bin/firefox</c> →
/// a Flatpak); a plain move is also handled by detection and by Add (ADR-0018).
/// </summary>
public sealed class EditBrowserCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IIconExtractor _iconExtractor;

    public EditBrowserCommand(IBrowserRepository browsers, IIconExtractor iconExtractor)
    {
        _browsers = browsers;
        _iconExtractor = iconExtractor;
    }

    /// <param name="browserId">The browser to change.</param>
    /// <param name="name">The new name; <c>"</c> is removed, and a blank name falls back to the file name.</param>
    /// <param name="executablePath">The program it starts: its current one, or another.</param>
    /// <returns>
    /// False, and nothing is changed, if no browser has this id, or another
    /// configured browser already has this program: the same executable is
    /// never configured twice.
    /// </returns>
    public bool Handle(string browserId, string name, string executablePath)
    {
        var configured = _browsers.GetAll();
        var browser = configured.FirstOrDefault(b => b.Id == browserId);
        if (browser is null)
            return false;

        var samePath = BrowserIdentity.FindMatches(configured, executablePath).SamePath;
        if (samePath is not null && samePath.Id != browserId)
            return false;

        var edited = browser with { Name = BrowserName.Clean(name, executablePath), ExecutablePath = executablePath };

        // Same program (paths compare ignoring case): the icon stays as it is.
        // Another program: its icon is extracted; if that fails, the old icon
        // is kept rather than lost.
        if (samePath is null)
            edited = edited with { IconPath = _iconExtractor.ExtractIcon(edited) ?? browser.IconPath };

        _browsers.Replace(edited);
        return true;
    }
}

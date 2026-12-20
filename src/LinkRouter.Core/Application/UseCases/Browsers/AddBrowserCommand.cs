using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): adds an executable the user picked, under the name they
/// confirmed (after <see cref="PreviewManualAddQuery"/>), or updates a
/// configured browser with it. The same executable is never configured twice,
/// and a new id is never one the history still holds, so a new browser never
/// takes over a removed one's choices (<see cref="BrowserIdentity"/>,
/// ADR-0017, ADR-0027).
/// </summary>
public sealed class AddBrowserCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IHistoryStore _history;
    private readonly IIconExtractor _iconExtractor;

    public AddBrowserCommand(IBrowserRepository browsers, IHistoryStore history, IIconExtractor iconExtractor)
    {
        _browsers = browsers;
        _history = history;
        _iconExtractor = iconExtractor;
    }

    /// <summary>
    /// If a configured browser already has this path, that browser is updated,
    /// whatever <paramref name="browserIdToUpdate"/> says. Otherwise, if the
    /// user chose to update one of the matches,
    /// <paramref name="browserIdToUpdate"/> names it. An updated browser gets the
    /// new path and a fresh icon, keeping its id, name and place in the list
    /// (renaming is done with <see cref="EditBrowserCommand"/>).
    /// Otherwise (null, or an id that is no longer configured) it is added as a
    /// new browser with a new id, under <paramref name="name"/>.
    /// </summary>
    /// <param name="executablePath">Full path of the executable the user picked.</param>
    /// <param name="name">The name for a new browser (see <see cref="BrowserName.Clean"/>); not used for an update.</param>
    /// <param name="browserIdToUpdate">Id of the configured browser to update, one of the matches from
    /// <see cref="PreviewManualAddQuery"/>; null to add a new browser (unless the path is already configured).</param>
    /// <exception cref="StorageException">The browser list can't be read or written right now; nothing was saved.</exception>
    public void Handle(string executablePath, string name, string? browserIdToUpdate)
    {
        var configured = _browsers.GetAll();

        // The same path always wins, so the dialog can't create a duplicate.
        var existing = BrowserIdentity.FindMatches(configured, executablePath).SamePath
                       ?? (browserIdToUpdate is null ? null : configured.FirstOrDefault(b => b.Id == browserIdToUpdate));

        if (existing is not null)
        {
            _browsers.ReplaceWithIcon(existing with { ExecutablePath = executablePath }, _iconExtractor);
            return;
        }

        var historyIds = _history.LoadHistory().Select(e => e.BrowserId);
        var id = BrowserIdentity.NewId(executablePath, configured.Select(b => b.Id), historyIds);
        _browsers.AddWithIcon(
            new Browser(id, BrowserName.Clean(name, executablePath), executablePath, IconPath: null), _iconExtractor);
    }
}

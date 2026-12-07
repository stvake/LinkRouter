using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.UseCases.Suggestion;

/// <summary>
/// Command (CQS): performs the user's choice. Launches the chosen browser and,
/// only if that succeeded, records the choice in the history log, which keeps
/// only the recent choices per domain (ADR-0026). Returns only whether it
/// worked, no data.
/// </summary>
public sealed class RecordChoiceCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IPreferenceStore _preferences;
    private readonly IBrowserLauncher _launcher;

    public RecordChoiceCommand(
        IBrowserRepository browsers,
        IPreferenceStore preferences,
        IBrowserLauncher launcher)
    {
        _browsers = browsers;
        _preferences = preferences;
        _launcher = launcher;
    }

    /// <returns>
    /// False if the browser isn't configured or couldn't be launched
    /// (e.g. its executable no longer exists); nothing is recorded then.
    /// True once the browser was launched, even if the choice couldn't be
    /// recorded: the link is open, and only this one entry is missing.
    /// </returns>
    public bool Handle(LinkDto link, string chosenBrowserId)
    {
        var browser = _browsers.GetAll().FirstOrDefault(b => b.Id == chosenBrowserId);
        if (browser is null)
            return false;

        var launched = _launcher.TryLaunch(browser, link.RawUrl);
        if (!launched)
            return false;

        var entry = new LinkOpenedEvent(link.Domain, browser.Id, link.ClickedAtUtc);

        // Usually the new entry is simply appended. When it pushes an older
        // choice for its domain out (or the history still holds entries from
        // before trimming existed), the history is rewritten without them.
        // Either write may fail (e.g. another popup is using the file); that
        // is ignored: the browser is already open.
        var history = _preferences.LoadHistory();
        var kept = HistoryTrim.KeepRecent(history.Append(entry).ToList());
        if (kept.Count == history.Count + 1)
            _preferences.AppendHistoryEntry(entry);
        else
            _preferences.ReplaceHistory(kept);

        return true;
    }
}

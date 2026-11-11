using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.UseCases.Suggestion;

/// <summary>
/// Command (CQS): performs the user's choice. Launches the chosen browser and,
/// only if that succeeded, appends the choice to the history log. Returns
/// only whether it worked, no data.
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
    /// </returns>
    public bool Handle(LinkDto link, string chosenBrowserId)
    {
        var browser = _browsers.GetAll().FirstOrDefault(b => b.Id == chosenBrowserId);
        if (browser is null)
            return false;

        var launched = _launcher.TryLaunch(browser, link.RawUrl);
        if (!launched)
            return false;

        _preferences.AppendHistoryEntry(new LinkOpenedEvent(link.Domain, browser.Id, link.ClickedAtUtc));
        return true;
    }
}

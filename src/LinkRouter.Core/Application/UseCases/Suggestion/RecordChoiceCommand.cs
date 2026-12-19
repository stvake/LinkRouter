using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.UseCases.Suggestion;

/// <summary>
/// Command (CQS): performs the user's choice. Launches the chosen browser and,
/// only if that succeeded, records the choice in the history log, which keeps
/// only the recent choices per domain (ADR-0026). A link the user excluded
/// from pre-selection isn't recorded (ADR-0028). Returns only whether it
/// worked, no data.
/// </summary>
public sealed class RecordChoiceCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IHistoryStore _history;
    private readonly IExcludedDomainsStore _excludedDomains;
    private readonly IRuleStore _rules;
    private readonly IBrowserLauncher _launcher;

    public RecordChoiceCommand(
        IBrowserRepository browsers,
        IHistoryStore history,
        IExcludedDomainsStore excludedDomains,
        IRuleStore rules,
        IBrowserLauncher launcher)
    {
        _browsers = browsers;
        _history = history;
        _excludedDomains = excludedDomains;
        _rules = rules;
        _launcher = launcher;
    }

    /// <returns>
    /// False if the browser isn't configured or couldn't be launched
    /// (e.g. its executable no longer exists); nothing is recorded then.
    /// True once the browser was launched, even if the choice couldn't be
    /// recorded: the link is open, and only this one entry is missing.
    /// </returns>
    /// <exception cref="StorageException">The browser list can't be read right now; nothing was launched.</exception>
    public bool Handle(LinkDto link, string chosenBrowserId)
    {
        var configured = _browsers.GetAll();
        var browser = configured.FirstOrDefault(b => b.Id == chosenBrowserId);
        if (browser is null)
            return false;

        var launched = _launcher.TryLaunch(browser, link.RawUrl);
        if (!launched)
            return false;

        try
        {
            Record(link, browser, configured);
        }
        catch (StorageException)
        {
            // The rules or the exclude list can't be read right now, so it's
            // unknown whether the user excluded this link: not recorded, to be
            // safe (ADR-0028, ADR-0032). The browser is already open.
        }
        return true;
    }

    /// <summary>Adds the choice to the history, unless the user excluded the link from pre-selection.</summary>
    private void Record(LinkDto link, Browser browser, IReadOnlyList<Browser> configured)
    {
        // Loaded once: deciding whether the link was excluded needs it, and so does trimming.
        var history = _history.LoadHistory();

        // Excluded from pre-selection by the user: its choices could never be
        // used, so they aren't kept (ADR-0028). Decided in the same order as the
        // pre-selection, by the same function (ADR-0029).
        var preselection = Preselection.Decide(
            RuleParser.ParseRules(_rules.LoadRulesText()),
            _excludedDomains.LoadExcludedDomains(),
            history,
            link.Domain,
            link.Path,
            configured);
        if (preselection.IsExcluded)
            return;

        var entry = new LinkOpenedEvent(link.Domain, browser.Id, link.ClickedAtUtc);

        // Usually the new entry is simply appended. When it pushes an older
        // choice for its domain out (or the history still holds entries from
        // before trimming existed), the history is rewritten without them.
        // Either write may fail (e.g. another popup is using the file); that
        // is ignored: the browser is already open.
        var kept = HistoryTrim.KeepRecent(history.Append(entry).ToList());
        if (kept.Count == history.Count + 1)
            _history.AppendHistoryEntry(entry);
        else
            _history.ReplaceHistory(kept);
    }
}

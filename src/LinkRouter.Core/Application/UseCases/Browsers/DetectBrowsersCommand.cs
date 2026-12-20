using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): finds the browsers installed on this machine, adds the new
/// ones and updates the configured ones that were found again or have moved.
/// What to do with each is decided by the pure <see cref="DetectionPlan.Decide"/>
/// (ADR-0034); this loads what it needs and saves the changes.
/// </summary>
public sealed class DetectBrowsersCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IHistoryStore _history;
    private readonly IBrowserAutoDetector _autoDetector;
    private readonly IIconExtractor _iconExtractor;
    private readonly IFileSystem _fileSystem;

    public DetectBrowsersCommand(
        IBrowserRepository browsers,
        IHistoryStore history,
        IBrowserAutoDetector autoDetector,
        IIconExtractor iconExtractor,
        IFileSystem fileSystem)
    {
        _browsers = browsers;
        _history = history;
        _autoDetector = autoDetector;
        _iconExtractor = iconExtractor;
        _fileSystem = fileSystem;
    }

    /// <exception cref="StorageException">
    /// The browser list can't be read or written right now. The changes are
    /// saved one by one, so some of them may have been saved.
    /// </exception>
    public void Handle()
    {
        var configured = _browsers.GetAll();

        var changes = DetectionPlan.Decide(
            configured,
            _autoDetector.DetectInstalledBrowsers(),
            goneIds: configured.Where(b => !_fileSystem.FileExists(b.ExecutablePath)).Select(b => b.Id).ToHashSet(),
            historyIds: _history.LoadHistory().Select(e => e.BrowserId).ToHashSet()
            );

        foreach (var change in changes)
        {
            if (change.IsNew)
                _browsers.AddWithIcon(change.Browser, _iconExtractor);
            else
                _browsers.ReplaceWithIcon(change.Browser, _iconExtractor);
        }
    }
}

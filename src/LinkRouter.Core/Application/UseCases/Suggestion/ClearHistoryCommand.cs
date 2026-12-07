using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Suggestion;

namespace LinkRouter.Core.Application.UseCases.Suggestion;

/// <summary>
/// Command (CQS): deletes the whole history, so the learned preferences start
/// over. The exclude list and the rules stay. Can't be undone.
/// </summary>
public sealed class ClearHistoryCommand
{
    private readonly IPreferenceStore _preferences;

    public ClearHistoryCommand(IPreferenceStore preferences)
    {
        _preferences = preferences;
    }

    public void Handle() => _preferences.ReplaceHistory(Array.Empty<LinkOpenedEvent>());
}

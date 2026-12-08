using LinkRouter.Core.Application.UseCases.Suggestion;

namespace LinkRouter.App.ViewModels;

/// <summary>The settings window's "History" section: clearing the learned choices (ADR-0026).</summary>
public sealed class HistorySectionViewModel : ViewModelBase
{
    private readonly ClearHistoryCommand _clearHistory;

    private string? _message;

    public HistorySectionViewModel(ClearHistoryCommand clearHistory)
    {
        _clearHistory = clearHistory;
    }

    /// <summary>Shown under the button after clearing. Null = nothing to show.</summary>
    public string? Message
    {
        get => _message;
        private set => SetField(ref _message, value);
    }

    /// <summary>
    /// Deletes the history at once, without asking, like Remove: only the
    /// learned pre-selections are lost, and they come back with new choices.
    /// </summary>
    public void Clear()
    {
        Message = _clearHistory.Handle()
            ? "History cleared."
            : "Couldn't clear the history right now. Try again.";
    }
}

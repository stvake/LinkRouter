namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// What editing a browser did. Like a command's bool (ADR-0010), it says only
/// how it went, no data.
/// </summary>
public enum EditBrowserOutcome
{
    NotSaved,             // no browser has this id, or another browser already has this program
    Saved,
    SavedAndRulesRenamed, // saved, and the saved rules now name the browser by its new name (ADR-0025)
}

namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// What adding an executable by hand would do, shown to the user before they
/// confirm. No behaviour, only data.
/// </summary>
public sealed record ManualAddPreviewDto(
    string SuggestedName, // pre-filled in the name field
    IReadOnlyList<ConfiguredBrowserDto> Matches, // configured browsers this executable may be; empty = a new browser
    bool IsSamePath // true => Matches is the one browser with exactly this path: it isn't added again (changed with Edit)
);

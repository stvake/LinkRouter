namespace LinkRouter.Core.Domain.Suggestion;

/// <summary>
/// One entry in the append-only history log: a link from <see cref="Domain"/>
/// was opened in the browser <see cref="BrowserId"/>. The per-domain browser
/// preference is derived from these entries; an entry is never modified once written.
/// </summary>
public sealed record LinkOpenedEvent(
    string Domain,
    string BrowserId,
    DateTimeOffset OpenedAtUtc
);

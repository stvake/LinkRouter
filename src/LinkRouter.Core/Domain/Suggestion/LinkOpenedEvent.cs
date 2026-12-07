namespace LinkRouter.Core.Domain.Suggestion;

/// <summary>
/// One entry in the history log: a link from <see cref="Domain"/> was opened
/// in the browser <see cref="BrowserId"/>. The per-domain browser preference is
/// derived from these entries. An entry is never modified once written; it is
/// dropped once newer choices for its domain push it out (ADR-0026).
/// </summary>
public sealed record LinkOpenedEvent(
    string Domain,
    string BrowserId,
    DateTimeOffset OpenedAtUtc
);

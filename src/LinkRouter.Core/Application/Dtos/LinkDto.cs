namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// A clicked link as plain data, passed from the app into the use cases.
/// No behaviour, only data.
/// </summary>
public sealed record LinkDto(
    string RawUrl,
    string Domain, // derived from RawUrl by LinkParser: lowercase, without a leading "www."
    string Path,   // derived from RawUrl by LinkParser: without query or fragment, decoded (e.g. "/wiki/Київ"); for rules
    DateTimeOffset ClickedAtUtc
);

namespace LinkRouter.Core.Application.Dtos;

/// <summary>
/// A clicked link as plain data, passed from the app into the use cases.
/// No behaviour, only data.
/// </summary>
public sealed record LinkDto(
    string RawUrl,
    string Domain, // normalized: lowercase, without a leading "www."
    DateTimeOffset ClickedAtUtc
);

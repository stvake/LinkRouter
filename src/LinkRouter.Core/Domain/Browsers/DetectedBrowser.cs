namespace LinkRouter.Core.Domain.Browsers;

/// <summary>
/// A browser found on the machine, before it is added to the configured list.
/// It has no id yet: ids are created once, when a browser is added (ADR-0017).
/// </summary>
public sealed record DetectedBrowser(string Name, string ExecutablePath);

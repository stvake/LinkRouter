using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Query (CQS): before an executable picked by the user is added, says which
/// configured browsers it may already be (<see cref="BrowserIdentity"/>) and
/// which name to pre-fill. Changes nothing; the user then confirms through
/// <see cref="AddBrowsersCommand.AddManually"/>.
/// </summary>
public sealed class PreviewManualAddQuery
{
    private readonly IBrowserRepository _browsers;
    private readonly IBrowserAutoDetector _autoDetector;

    public PreviewManualAddQuery(IBrowserRepository browsers, IBrowserAutoDetector autoDetector)
    {
        _browsers = browsers;
        _autoDetector = autoDetector;
    }

    /// <returns>
    /// The matches: the browser with the same path if there is one (then
    /// IsSamePath is true: it is already configured), otherwise every browser
    /// with the same executable name. The suggested name is the name of the
    /// browser with the same path, otherwise the known name of a well-known
    /// browser, otherwise the file name. Not the name of a browser that only
    /// shares the executable name: the name is used for adding a separate
    /// browser, and rules can't name two browsers with one name (ADR-0021).
    /// </returns>
    public ManualAddPreviewDto Handle(string executablePath)
    {
        var matches = BrowserIdentity.FindMatches(_browsers.GetAll(), executablePath);
        var matched = matches.SamePath is not null ? new[] { matches.SamePath } : matches.SameExecutableName;

        var suggestedName = matches.SamePath?.Name
                            ?? _autoDetector.KnownName(executablePath)
                            ?? Path.GetFileNameWithoutExtension(executablePath);

        return new ManualAddPreviewDto(
            suggestedName,
            matched.Select(b => new ConfiguredBrowserDto(b.Id, b.Name, b.ExecutablePath, b.IconPath)).ToList(),
            IsSamePath: matches.SamePath is not null);
    }
}

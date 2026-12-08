using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Query (CQS): which other configured browser already starts this program,
/// if any (<see cref="BrowserIdentity.OtherWithSamePath"/>). The edit dialog
/// asks before saving; <see cref="EditBrowserCommand"/> applies the same rule
/// when it saves. No side effects.
/// </summary>
public sealed class ProgramInUseQuery
{
    private readonly IBrowserRepository _browsers;

    public ProgramInUseQuery(IBrowserRepository browsers)
    {
        _browsers = browsers;
    }

    /// <param name="executablePath">The program chosen for the browser.</param>
    /// <param name="browserId">The browser being edited: its own program doesn't count.</param>
    /// <returns>The other browser with this program, or null if there is none.</returns>
    public ConfiguredBrowserDto? Handle(string executablePath, string browserId) =>
        BrowserIdentity.OtherWithSamePath(_browsers.GetAll(), executablePath, browserId) is { } other
            ? new ConfiguredBrowserDto(other.Id, other.Name, other.ExecutablePath, other.IconPath)
            : null;
}

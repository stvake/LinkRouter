using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Query (CQS): is this the first run, i.e. has no browser list been saved
/// yet? Then the popup asks how to set browsers up. An empty list that was
/// saved (every browser removed on purpose) is not a first run. No side effects.
/// </summary>
public sealed class IsFirstRunQuery
{
    private readonly IBrowserRepository _browsers;

    public IsFirstRunQuery(IBrowserRepository browsers)
    {
        _browsers = browsers;
    }

    public bool Handle() => !_browsers.HasStoredList();
}

using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;

namespace LinkRouter.Core.Application.UseCases.LinkHandling;

/// <summary>
/// Query (CQS): is the app registered as the link handler, and for this copy
/// (the running executable) or for another one? No side effects.
/// </summary>
public sealed class GetLinkHandlerStatusQuery
{
    private readonly ILinkHandlerRegistration _registration;
    private readonly string _currentExecutablePath;

    public GetLinkHandlerStatusQuery(ILinkHandlerRegistration registration, string currentExecutablePath)
    {
        _registration = registration;
        _currentExecutablePath = currentExecutablePath;
    }

    public LinkHandlerStatusDto Handle()
    {
        var registeredPath = _registration.GetRegisteredExecutablePath();
        if (registeredPath is null)
            return new LinkHandlerStatusDto(LinkHandlerState.NotRegistered, null, _registration.SetsDefaultDirectly);

        // Ignoring case, like browser paths (BrowserIdentity): Windows paths are case-insensitive.
        var state = string.Equals(registeredPath, _currentExecutablePath, StringComparison.OrdinalIgnoreCase)
            ? LinkHandlerState.ThisCopy
            : LinkHandlerState.OtherCopy;
        return new LinkHandlerStatusDto(state, registeredPath, _registration.SetsDefaultDirectly);
    }
}

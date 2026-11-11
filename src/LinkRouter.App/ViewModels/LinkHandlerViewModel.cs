using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.LinkHandling;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the "Link handling" section of the settings window: whether
/// this copy of the app is registered for links, and registering or
/// unregistering it. Exists only where the OS has a registration adapter
/// (Windows); elsewhere the section is hidden.
/// After registering, Windows' default-apps settings are opened, where the
/// user makes the app the default for links (it can't do that itself).
/// </summary>
public sealed class LinkHandlerViewModel : ViewModelBase
{
    private readonly GetLinkHandlerStatusQuery _getStatus;
    private readonly RegisterLinkHandlerCommand _register;
    private readonly UnregisterLinkHandlerCommand _unregister;
    private readonly OpenDefaultAppsSettingsCommand _openDefaultApps;

    private string _statusText = "";
    private bool _isRegistered;
    private string? _warning;

    public LinkHandlerViewModel(
        GetLinkHandlerStatusQuery getStatus,
        RegisterLinkHandlerCommand register,
        UnregisterLinkHandlerCommand unregister,
        OpenDefaultAppsSettingsCommand openDefaultApps)
    {
        _getStatus = getStatus;
        _register = register;
        _unregister = unregister;
        _openDefaultApps = openDefaultApps;

        Reload();
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetField(ref _statusText, value);
    }

    /// <summary>Registered for any copy: only then are Unregister and opening the settings offered.</summary>
    public bool IsRegistered
    {
        get => _isRegistered;
        private set => SetField(ref _isRegistered, value);
    }

    /// <summary>Shown when an action failed. Null = nothing to show.</summary>
    public string? Warning
    {
        get => _warning;
        private set => SetField(ref _warning, value);
    }

    /// <summary>Registers this copy, then opens Windows' settings for it.</summary>
    /// <returns>True if the settings were opened (the app then closes).</returns>
    public bool Register()
    {
        var registered = _register.Handle();
        Reload();
        if (!registered)
        {
            Warning = "Couldn't register Link Router for links.";
            return false;
        }

        return OpenDefaultAppsSettings();
    }

    /// <summary>
    /// Unregisters, whichever copy is registered. The settings window stays
    /// open and shows the new status; another default browser should already
    /// have been chosen in Windows Settings.
    /// </summary>
    public void Unregister()
    {
        var unregistered = _unregister.Handle();
        Reload();
        if (!unregistered)
            Warning = "Couldn't unregister Link Router.";
    }

    /// <returns>True if the settings were opened (the app then closes).</returns>
    public bool OpenDefaultAppsSettings()
    {
        if (_openDefaultApps.Handle())
            return true;

        Warning = "Couldn't open Windows Settings. Open Settings > Apps > Default apps yourself.";
        return false;
    }

    private void Reload()
    {
        var status = _getStatus.Handle();
        IsRegistered = status.State != LinkHandlerState.NotRegistered;
        StatusText = status.State switch
        {
            LinkHandlerState.NotRegistered =>
                "Not registered: Windows doesn't offer Link Router as an app for links.",
            LinkHandlerState.ThisCopy =>
                "Registered for this copy. Links open here once Link Router is the default app for HTTP and HTTPS in Windows Settings.",
            _ =>
                $"Registered for another copy: {status.RegisteredExecutablePath}. Register this copy to use it instead.",
        };
        Warning = null;
    }
}

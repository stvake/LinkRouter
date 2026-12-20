using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.LinkHandling;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the "Link handling" section of the settings window: whether
/// this copy of the app is registered for links, and registering or
/// unregistering it. Exists only if the path of the running executable is known.
/// On Windows, registering then opens Windows' default-apps settings, where the
/// user makes the app the default for links (it can't do that itself); on
/// Linux, registering makes it the default directly (ADR-0024), and the texts
/// and the "Open Windows default apps" button follow that.
/// </summary>
public sealed class LinkHandlerViewModel : ViewModelBase
{
    private readonly GetLinkHandlerStatusQuery _getStatus;
    private readonly RegisterLinkHandlerCommand _register;
    private readonly UnregisterLinkHandlerCommand _unregister;
    private readonly OpenDefaultAppsSettingsCommand _openDefaultApps;

    private string _statusText = "";
    private string _hintText = "";
    private bool _isRegistered;
    private bool _offersDefaultAppsSettings;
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

    /// <summary>What registering and unregistering do on this OS, shown under the buttons.</summary>
    public string HintText
    {
        get => _hintText;
        private set => SetField(ref _hintText, value);
    }

    /// <summary>
    /// The OS settings decide the default (Windows): the "Open … default apps"
    /// button is shown. False where registering makes the app the default (Linux).
    /// </summary>
    public bool OffersDefaultAppsSettings
    {
        get => _offersDefaultAppsSettings;
        private set => SetField(ref _offersDefaultAppsSettings, value);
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

    /// <summary>
    /// Registers this copy. On Windows, then opens Windows' settings for it; on
    /// Linux it is already the default, and the settings window stays open.
    /// </summary>
    /// <returns>True if Windows' settings were opened (the app then closes).</returns>
    public bool Register()
    {
        var registered = _register.Handle();
        Reload();
        if (!registered)
        {
            Warning = "Couldn't register Link Router for links.";
            return false;
        }

        return OffersDefaultAppsSettings && OpenDefaultAppsSettings();
    }

    /// <summary>
    /// Unregisters, whichever copy is registered. The settings window stays
    /// open and shows the new status. On Windows, another default browser
    /// should already have been chosen in Windows Settings; on Linux, links go
    /// back to the browser that was the default before registering.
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
        OffersDefaultAppsSettings = !status.SetsDefaultDirectly;

        StatusText = (status.State, status.SetsDefaultDirectly) switch
        {
            (LinkHandlerState.NotRegistered, false) =>
                "Not registered: Windows doesn't offer Link Router as an app for links.",
            (LinkHandlerState.NotRegistered, true) =>
                "Not registered: Link Router doesn't receive links.",
            (LinkHandlerState.ThisCopy, false) =>
                "Registered for this copy. Links open here once Link Router is the default app for HTTP and HTTPS in Windows Settings.",
            (LinkHandlerState.ThisCopy, true) =>
                "Registered for this copy. Registering made Link Router the default app for links.",
            _ =>
                $"Registered for another copy: {status.RegisteredExecutablePath}. Register this copy to use it instead.",
        };

        HintText = status.SetsDefaultDirectly
            ? "Registering makes Link Router the default app for links. Unregistering gives links back to the browser that was the default before."
            : "Registering opens Windows Settings, where Link Router is made the default app for links, and closes Link Router. Before unregistering, make another browser the default there.";

        Warning = null;
    }
}

namespace LinkRouter.App.ViewModels;

/// <summary>
/// View model for the settings window: one view model per section, and what
/// spans two of them, browsers and rules:
/// <list type="bullet">
///   <item>renaming a browser can rewrite the saved rules (ADR-0025), so the
///   browsers section needs to know about unsaved rule edits, and the rules
///   section reloads after such a rename;</item>
///   <item>rules name browsers, so they are checked again whenever the browsers change.</item>
/// </list>
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    public SettingsViewModel(
        BrowsersSectionViewModel browsersSection,
        RulesSectionViewModel rulesSection,
        ExcludedSitesSectionViewModel excludedSitesSection,
        HistorySectionViewModel historySection,
        LinkHandlerViewModel? linkHandler)
    {
        BrowsersSection = browsersSection;
        RulesSection = rulesSection;
        ExcludedSitesSection = excludedSitesSection;
        HistorySection = historySection;
        LinkHandler = linkHandler;

        // "+=" subscribes a method to an event: it is called each time the event is raised.
        BrowsersSection.Reloaded += RulesSection.CheckSavedRules;
    }

    public BrowsersSectionViewModel BrowsersSection { get; }

    public RulesSectionViewModel RulesSection { get; }

    public ExcludedSitesSectionViewModel ExcludedSitesSection { get; }

    public HistorySectionViewModel HistorySection { get; }

    /// <summary>
    /// The "Link handling" section; null where the OS has no registration
    /// adapter (neither Windows nor Linux), and the section is then hidden.
    /// </summary>
    public LinkHandlerViewModel? LinkHandler { get; }

    /// <summary>
    /// The view model for the edit-browser dialog, for the selected browser;
    /// null if none is selected. It is told about unsaved rule edits, which a
    /// rename would replace.
    /// </summary>
    public EditBrowserViewModel? CreateEditBrowser() =>
        BrowsersSection.CreateEditBrowser(RulesSection.HasUnsavedRules);

    /// <summary>
    /// After the edit dialog saved: loads the browsers again, and also the rules
    /// if the rename changed the saved ones, or may have (ADR-0025).
    /// Unsaved rule edits are then replaced, as the dialog said; otherwise they stay.
    /// </summary>
    public void ReloadAfterEdit(EditBrowserViewModel edit)
    {
        BrowsersSection.Reload();
        if (edit.RulesMayHaveChanged)
            RulesSection.Reload();
    }
}

using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Domain.Rules;

namespace LinkRouter.Core.Application.UseCases.Browsers;

/// <summary>
/// Command (CQS): changes a configured browser's name and program. It keeps
/// its id (so its history, ADR-0017) and its place in the list. Changing the
/// program is meant for a browser whose new program can't be matched by file
/// name, e.g. after it was installed another way (<c>/usr/bin/firefox</c> →
/// a Flatpak); a plain move is also handled by detection and by Add (ADR-0018).
/// Rules name browsers by name (ADR-0021), so a rename is also made in the
/// rules that name the browser (ADR-0025).
/// </summary>
public sealed class EditBrowserCommand
{
    private readonly IBrowserRepository _browsers;
    private readonly IIconExtractor _iconExtractor;
    private readonly IRuleStore _rules;

    public EditBrowserCommand(IBrowserRepository browsers, IIconExtractor iconExtractor, IRuleStore rules)
    {
        _browsers = browsers;
        _iconExtractor = iconExtractor;
        _rules = rules;
    }

    /// <param name="browserId">The browser to change.</param>
    /// <param name="name">The new name; <c>"</c> is removed, and a blank name falls back to the file name.</param>
    /// <param name="executablePath">The program it starts: its current one, or another.</param>
    /// <returns>
    /// <see cref="EditBrowserOutcome.NotSaved"/>, and nothing is changed, if no
    /// browser has this id, or another configured browser already has this
    /// program (<see cref="BrowserIdentity.OtherWithSamePath"/>): the same
    /// executable is never configured twice. Otherwise whether the rename also
    /// changed the saved rules, so the settings window knows to show them again.
    /// </returns>
    public EditBrowserOutcome Handle(string browserId, string name, string executablePath)
    {
        var configured = _browsers.GetAll();
        var browser = configured.FirstOrDefault(b => b.Id == browserId);
        if (browser is null || BrowserIdentity.OtherWithSamePath(configured, executablePath, browserId) is not null)
            return EditBrowserOutcome.NotSaved;

        var edited = browser with { Name = BrowserName.Clean(name, executablePath), ExecutablePath = executablePath };

        // Same program (paths compare ignoring case): the icon stays as it is.
        // Another program: its icon is extracted; if that fails, the old icon
        // is kept rather than lost.
        var sameProgram = BrowserIdentity.FindMatches(new[] { browser }, executablePath).SamePath is not null;
        if (!sameProgram)
            edited = edited with { IconPath = _iconExtractor.ExtractIcon(edited) ?? browser.IconPath };

        // Any change counts, also of case only: rules ignore case, but then
        // they show the name as it is now written.
        // The rules are saved before the browser. If either save fails, the
        // browser still has its old name, so saving again is still a rename
        // and finishes whatever is missing.
        var rulesRenamed = edited.Name != browser.Name && RenameInRules(configured, browser, edited.Name);

        _browsers.Replace(edited);

        return rulesRenamed ? EditBrowserOutcome.SavedAndRulesRenamed : EditBrowserOutcome.Saved;
    }

    /// <summary>
    /// Makes the rules that named the browser name it by its new name. Not if
    /// another browser had the same old name: those rules were skipped as
    /// ambiguous, and which of the two browsers they meant is unknown.
    /// The rules are saved only if something changed.
    /// </summary>
    /// <returns>Whether the saved rules changed.</returns>
    private bool RenameInRules(IReadOnlyList<Browser> configured, Browser before, string newName)
    {
        if (configured.Any(b => b.Id != before.Id && string.Equals(b.Name, before.Name, StringComparison.OrdinalIgnoreCase)))
            return false;

        var text = _rules.LoadRulesText();
        var renamed = RuleRewriter.RenameBrowser(text, before.Name, newName);
        if (renamed == text)
            return false;

        _rules.SaveRulesText(renamed);
        return true;
    }
}

using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

public class EditBrowserCommandTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", "icons/chrome.png");
    private static readonly Browser Firefox = new("firefox", "Mozilla Firefox", "/usr/bin/firefox", "icons/firefox.png");

    private static (FakeBrowserRepository Browsers, FakeIconExtractor Extractor, FakeRuleStore Rules, EditBrowserCommand Command)
        Setup()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Browsers.AddRange(new[] { Chrome, Firefox });
        var extractor = new FakeIconExtractor();
        var rules = new FakeRuleStore();
        return (browsers, extractor, rules, new EditBrowserCommand(browsers, extractor, rules));
    }

    [Fact]
    public void Rename_KeepsIdProgramIconAndPlace_AndExtractsNothing()
    {
        var (browsers, extractor, _, command) = Setup();

        var saved = command.Handle("firefox", "  Play  ", "/usr/bin/firefox");

        Assert.Equal(EditBrowserOutcome.Saved, saved); // no rules name it
        Assert.Equal(new[] { Chrome, Firefox with { Name = "Play" } }, browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void AnotherProgram_GetsItsIcon_KeepsIdNameAndPlace()
    {
        var (browsers, extractor, _, command) = Setup();
        const string flatpak = "/var/lib/flatpak/exports/bin/org.mozilla.firefox"; // another file name: Add can't match it
        extractor.IconPathsById["firefox"] = "icons/firefox-new.png";

        command.Handle("firefox", "Mozilla Firefox", flatpak);

        Assert.Equal(
            new[] { Chrome, Firefox with { ExecutablePath = flatpak, IconPath = "icons/firefox-new.png" } },
            browsers.Browsers);
    }

    [Fact]
    public void AnotherProgram_WithoutAnIcon_KeepsTheOldIcon()
    {
        var (browsers, extractor, _, command) = Setup(); // the fake extracts nothing for "firefox"

        command.Handle("firefox", "Mozilla Firefox", "/opt/firefox/firefox");

        Assert.Equal("icons/firefox.png", browsers.Browsers[1].IconPath);
        Assert.Equal(new[] { "firefox" }, extractor.RequestedIds); // it was tried
    }

    [Fact]
    public void SameProgram_WrittenInAnotherCase_IsNotAnotherProgram()
    {
        var (_, extractor, _, command) = Setup();

        command.Handle("chrome", "Google Chrome", "/FAKE/Google/Chrome.exe");

        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void ProgramOfAnotherBrowser_IsRefused_NothingChanges()
    {
        var (browsers, extractor, _, command) = Setup();

        var saved = command.Handle("firefox", "Mozilla Firefox", "/fake/google/chrome.exe");

        Assert.Equal(EditBrowserOutcome.NotSaved, saved); // the same executable is never configured twice
        Assert.Equal(new[] { Chrome, Firefox }, browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void UnknownId_IsRefused_NothingChanges()
    {
        var (browsers, _, _, command) = Setup();

        var saved = command.Handle("opera", "Opera", "/fake/opera/opera.exe");

        Assert.Equal(EditBrowserOutcome.NotSaved, saved);
        Assert.Equal(new[] { Chrome, Firefox }, browsers.Browsers);
    }

    // ---- Rules follow a rename (ADR-0025) ----

    [Fact]
    public void Rename_RenamesTheBrowserInTheRulesThatNameIt()
    {
        var (_, _, rules, command) = Setup();
        rules.Text = "host(a) -> \"Mozilla Firefox\"\nhost(b) -> \"Google Chrome\"";

        var outcome = command.Handle("firefox", "Play", "/usr/bin/firefox");

        Assert.Equal(EditBrowserOutcome.SavedAndRulesRenamed, outcome);

        Assert.Equal("host(a) -> \"Play\"\nhost(b) -> \"Google Chrome\"", rules.Text);
    }

    [Fact]
    public void Rename_WhenAnotherBrowserHadTheSameName_LeavesTheRulesAlone()
    {
        var (browsers, _, rules, command) = Setup();
        browsers.Browsers.Add(new Browser("firefox-2", "Mozilla Firefox", "/fake/tor/firefox.exe", null));
        rules.Text = "host(a) -> \"Mozilla Firefox\""; // skipped as ambiguous: which one it meant is unknown

        var outcome = command.Handle("firefox-2", "Tor Browser", "/fake/tor/firefox.exe");

        Assert.Equal(EditBrowserOutcome.Saved, outcome);

        Assert.Equal("host(a) -> \"Mozilla Firefox\"", rules.Text);
    }

    // ---- A save that fails: saving again finishes the rename ----

    [Fact]
    public void Rename_RulesCantBeSaved_NothingChanges_AndSavingAgainRenamesBoth()
    {
        var (browsers, _, rules, command) = Setup();
        rules.Text = "host(a) -> \"Mozilla Firefox\"";
        rules.FailSaves = true;

        Assert.Throws<StorageException>(() => command.Handle("firefox", "Play", "/usr/bin/firefox"));

        Assert.Equal(new[] { Chrome, Firefox }, browsers.Browsers);

        rules.FailSaves = false;
        var outcome = command.Handle("firefox", "Play", "/usr/bin/firefox");

        Assert.Equal(EditBrowserOutcome.SavedAndRulesRenamed, outcome);
        Assert.Equal("Play", browsers.Browsers[1].Name);
        Assert.Equal("host(a) -> \"Play\"", rules.Text);
    }

    [Fact]
    public void Rename_RulesCantBeRead_NothingChanges()
    {
        var (browsers, _, rules, command) = Setup();
        rules.FailLoads = true; // renaming only the browser would leave its rules with the old name

        Assert.Throws<StorageException>(() => command.Handle("firefox", "Play", "/usr/bin/firefox"));

        Assert.Equal(new[] { Chrome, Firefox }, browsers.Browsers);
    }

    [Fact]
    public void Rename_BrowserCantBeSaved_SavingAgainEndsWithBothRenamed()
    {
        var (browsers, _, rules, command) = Setup();
        rules.Text = "host(a) -> \"Mozilla Firefox\"";
        browsers.FailSaves = true;

        Assert.Throws<StorageException>(() => command.Handle("firefox", "Play", "/usr/bin/firefox"));

        browsers.FailSaves = false;
        command.Handle("firefox", "Play", "/usr/bin/firefox");

        Assert.Equal("Play", browsers.Browsers[1].Name);
        Assert.Equal("host(a) -> \"Play\"", rules.Text);
    }
}

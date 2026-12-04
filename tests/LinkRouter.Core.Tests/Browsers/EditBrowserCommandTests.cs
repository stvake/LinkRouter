using LinkRouter.Core.Application.UseCases.Browsers;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.Browsers;

public class EditBrowserCommandTests
{
    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", "icons/chrome.png");
    private static readonly Browser Firefox = new("firefox", "Mozilla Firefox", "/usr/bin/firefox", "icons/firefox.png");

    private static (FakeBrowserRepository Browsers, FakeIconExtractor Extractor, EditBrowserCommand Command) Setup()
    {
        var browsers = new FakeBrowserRepository();
        browsers.Browsers.AddRange(new[] { Chrome, Firefox });
        var extractor = new FakeIconExtractor();
        return (browsers, extractor, new EditBrowserCommand(browsers, extractor));
    }

    [Fact]
    public void Rename_KeepsIdProgramIconAndPlace_AndExtractsNothing()
    {
        var (browsers, extractor, command) = Setup();

        var saved = command.Handle("firefox", "  Play  ", "/usr/bin/firefox");

        Assert.True(saved);
        Assert.Equal(new[] { Chrome, Firefox with { Name = "Play" } }, browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void AnotherProgram_GetsItsIcon_KeepsIdNameAndPlace()
    {
        var (browsers, extractor, command) = Setup();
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
        var (browsers, extractor, command) = Setup(); // the fake extracts nothing for "firefox"

        command.Handle("firefox", "Mozilla Firefox", "/opt/firefox/firefox");

        Assert.Equal("icons/firefox.png", browsers.Browsers[1].IconPath);
        Assert.Equal(new[] { "firefox" }, extractor.RequestedIds); // it was tried
    }

    [Fact]
    public void SameProgram_WrittenInAnotherCase_IsNotAnotherProgram()
    {
        var (_, extractor, command) = Setup();

        command.Handle("chrome", "Google Chrome", "/FAKE/Google/Chrome.exe");

        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void ProgramOfAnotherBrowser_IsRefused_NothingChanges()
    {
        var (browsers, extractor, command) = Setup();

        var saved = command.Handle("firefox", "Mozilla Firefox", "/fake/google/chrome.exe");

        Assert.False(saved); // the same executable is never configured twice
        Assert.Equal(new[] { Chrome, Firefox }, browsers.Browsers);
        Assert.Empty(extractor.RequestedIds);
    }

    [Fact]
    public void UnknownId_IsRefused_NothingChanges()
    {
        var (browsers, _, command) = Setup();

        var saved = command.Handle("opera", "Opera", "/fake/opera/opera.exe");

        Assert.False(saved);
        Assert.Equal(new[] { Chrome, Firefox }, browsers.Browsers);
    }
}

using LinkRouter.Infrastructure.Linux;
using Xunit;

namespace LinkRouter.Infrastructure.Tests.Linux;

/// <summary>
/// Tests reading .desktop files, from temporary data folders, so they run on
/// any OS.
/// </summary>
public class DesktopEntryTests : TempFolderTests
{
    /// <summary>Writes an entry into <c>&lt;dataFolder&gt;/applications</c>; returns the data folder.</summary>
    private string WriteEntry(string dataFolder, string fileName, string contents)
    {
        var fullPath = Path.Combine(Folder, dataFolder);
        var applications = Path.Combine(fullPath, "applications");
        Directory.CreateDirectory(applications);
        File.WriteAllText(Path.Combine(applications, fileName), contents);
        return fullPath;
    }

    [Fact]
    public void ReadsTheKeysOfTheMainGroup_Only()
    {
        var data = WriteEntry("share", "firefox.desktop", """
            # a comment
            [Desktop Entry]
            Name=Firefox
            Name[uk]=Вогнелис
            Exec=firefox %u
            TryExec = firefox
            Icon=firefox-icon
            Categories=Network;WebBrowser;

            [Desktop Action new-private-window]
            Name=New Private Window
            Exec=firefox --private-window %u
            """);

        var entry = Assert.Single(DesktopEntry.ReadFrom(new[] { data }));

        Assert.Equal(Path.Combine(data, "applications", "firefox.desktop"), entry.FilePath);
        Assert.Equal("Firefox", entry.Name);
        Assert.Equal("firefox %u", entry.Exec);
        Assert.Equal("firefox", entry.TryExec);
        Assert.Equal("firefox-icon", entry.Icon);
        Assert.Equal(new[] { "Network", "WebBrowser" }, entry.Categories);
        Assert.False(entry.Hidden);
    }

    [Fact]
    public void MissingKeys_AreNullOrEmpty()
    {
        var data = WriteEntry("share", "a.desktop", "[Desktop Entry]\nName=A");

        var entry = Assert.Single(DesktopEntry.ReadFrom(new[] { data }));

        Assert.Null(entry.Exec);
        Assert.Null(entry.Icon);
        Assert.Empty(entry.Categories);
    }

    [Fact]
    public void Escapes_AreResolved()
    {
        var data = WriteEntry("share", "a.desktop", @"[Desktop Entry]" + "\n" + @"Name=My\sBrowser \\ Beta");

        Assert.Equal(@"My Browser \ Beta", Assert.Single(DesktopEntry.ReadFrom(new[] { data })).Name);
    }

    [Fact]
    public void EntryInAnEarlierFolder_HidesOneWithTheSameFileName()
    {
        var user = WriteEntry("user", "firefox.desktop", "[Desktop Entry]\nName=Mine");
        var system = WriteEntry("system", "firefox.desktop", "[Desktop Entry]\nName=System");
        WriteEntry("system", "opera.desktop", "[Desktop Entry]\nName=Opera");

        var entries = DesktopEntry.ReadFrom(new[] { user, system });

        Assert.Equal(new[] { "Mine", "Opera" }, entries.Select(e => e.Name));
    }

    [Fact]
    public void HiddenEntry_IsReturned_AndStillHidesLaterOnes()
    {
        // How a user removes a system entry: an own one with Hidden=true.
        var user = WriteEntry("user", "firefox.desktop", "[Desktop Entry]\nName=Firefox\nHidden=true");
        var system = WriteEntry("system", "firefox.desktop", "[Desktop Entry]\nName=Firefox");

        Assert.True(Assert.Single(DesktopEntry.ReadFrom(new[] { user, system })).Hidden);
    }

    [Fact]
    public void FoldersWithoutEntries_AndFilesThatArentEntries_AreSkipped()
    {
        var data = WriteEntry("share", "broken.desktop", "just some text");

        Assert.Empty(DesktopEntry.ReadFrom(new[] { Path.Combine(Folder, "missing"), data }));
    }
}

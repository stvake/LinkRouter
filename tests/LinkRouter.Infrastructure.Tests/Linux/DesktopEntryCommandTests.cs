using LinkRouter.Infrastructure.Linux;
using Xunit;

namespace LinkRouter.Infrastructure.Tests.Linux;

/// <summary>
/// Tests which program a desktop entry's Exec line runs for a link. The
/// programs are empty files in a temporary folder, named by their full paths,
/// so the tests run on any OS. Looking a bare name up in PATH isn't covered.
/// </summary>
public class DesktopEntryCommandTests : TempFolderTests
{
    private static DesktopEntry Entry(string? exec, string filePath = "/usr/share/applications/browser.desktop") =>
        new(filePath, "Browser", exec, TryExec: null, Icon: null, Categories: new[] { "WebBrowser" }, Hidden: false);

    /// <summary>Creates a program: an empty file, which is all the code checks for.</summary>
    private string CreateProgram(params string[] path)
    {
        var fullPath = Path.Combine(path.Prepend(Folder).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, "");
        return fullPath;
    }

    /// <summary>A path as an Exec line writes it in quotes (a backslash is doubled; Windows' temporary folder has them).</summary>
    private static string Quoted(string path) => "\"" + path.Replace("\\", "\\\\") + "\"";

    [Theory]
    [InlineData("")]
    [InlineData(" %u")]
    [InlineData(" %U")]
    [InlineData(" @@u %u @@")] // Flatpak's file forwarding
    public void OneProgramWithTheLink_IsThatProgram(string arguments)
    {
        var browser = CreateProgram("my browser"); // the space needs the quotes

        Assert.Equal(browser, DesktopEntryCommand.UrlProgram(Entry(Quoted(browser) + arguments)));
    }

    [Fact]
    public void VariablesSetWithEnv_AreSkipped()
    {
        var browser = CreateProgram("chromium");

        Assert.Equal(browser, DesktopEntryCommand.UrlProgram(Entry($"env HINT=/a/b.desktop LANG=C {Quoted(browser)} %U")));
    }

    [Theory]
    [InlineData(" --settings")]
    [InlineData(" --new-window %u")]
    [InlineData(" --launch WebBrowser %u")]
    public void AnyOtherArgument_MeansItIsNotJustABrowser(string arguments)
    {
        var browser = CreateProgram("browser");

        Assert.Null(DesktopEntryCommand.UrlProgram(Entry(Quoted(browser) + arguments)));
    }

    [Fact]
    public void NoUsableCommand_IsNull()
    {
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry(exec: null)));
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry("")));
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry("%u")));
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry("env A=b")));
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry("\"/never/closed %u")));
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry("bin/browser %u"))); // relative paths aren't allowed
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry(Quoted(Path.Combine(Folder, "uninstalled")) + " %u")));
    }

    // ---- Flatpak: run through the script it exports for the app ----

    private const string FlatpakRun = "/usr/bin/flatpak run --branch=stable --arch=x86_64 --command=firefox --file-forwarding org.mozilla.firefox";

    private string FlatpakEntryPath => Path.Combine(Folder, "exports", "share", "applications", "org.mozilla.firefox.desktop");

    [Fact]
    public void FlatpakApp_IsItsExportedScript()
    {
        var script = CreateProgram("exports", "bin", "org.mozilla.firefox");

        Assert.Equal(script, DesktopEntryCommand.UrlProgram(Entry(FlatpakRun + " @@u %u @@", FlatpakEntryPath)));
    }

    [Fact]
    public void FlatpakApp_WithAnotherArgument_IsNull()
    {
        CreateProgram("exports", "bin", "org.mozilla.firefox");

        Assert.Null(DesktopEntryCommand.UrlProgram(Entry(FlatpakRun + " --private-window", FlatpakEntryPath)));
    }

    [Fact]
    public void FlatpakApp_WithoutItsScript_IsNull()
    {
        Assert.Null(DesktopEntryCommand.UrlProgram(Entry(FlatpakRun + " %u", FlatpakEntryPath)));
    }
}

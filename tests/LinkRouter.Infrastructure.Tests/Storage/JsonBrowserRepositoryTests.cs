using LinkRouter.Core.Application;
using LinkRouter.Core.Domain.Browsers;
using LinkRouter.Infrastructure.Storage;
using Xunit;

namespace LinkRouter.Infrastructure.Tests.Storage;

public class JsonBrowserRepositoryTests : StorageTests
{
    private const string FileName = "browsers.json";

    private static readonly Browser Chrome = new("chrome", "Google Chrome", "/fake/google/chrome.exe", "icons/chrome.png");
    private static readonly Browser Firefox = new("firefox", "Mozilla Firefox", "/fake/mozilla/firefox.exe", null);

    private JsonBrowserRepository Repository() => new(DataFolder);

    [Fact]
    public void NothingSavedYet_IsEmpty_AndReadingCreatesNothing()
    {
        var repository = Repository();

        Assert.Empty(repository.GetAll());
        Assert.False(repository.HasStoredList()); // a first run (ADR-0019)
        Assert.False(Directory.Exists(DataFolder));
    }

    [Fact]
    public void SavedBrowsers_AreReadBack_InOrder()
    {
        Repository().Add(Chrome);
        Repository().Add(Firefox);

        Assert.Equal(new[] { Chrome, Firefox }, Repository().GetAll()); // a new one each time, like a new process
    }

    [Fact]
    public void Replace_KeepsThePlace()
    {
        var repository = Repository();
        repository.Add(Chrome);
        repository.Add(Firefox);

        repository.Replace(Chrome with { Name = "Work" });

        Assert.Equal(new[] { Chrome with { Name = "Work" }, Firefox }, repository.GetAll());
    }

    [Fact]
    public void RemovingTheLastBrowser_LeavesASavedEmptyList()
    {
        var repository = Repository();
        repository.Add(Chrome);

        repository.Remove("chrome");

        Assert.Empty(repository.GetAll());
        Assert.True(repository.HasStoredList()); // not a first run again (ADR-0019)
    }

    // ---- Damaged (ADR-0015) ----

    [Theory]
    [InlineData("[ { \"Id\": \"chrome\", ")] // cut off
    [InlineData("null")]
    [InlineData("")]
    public void DamagedFile_ReadsAsEmpty_IsNotChangedByReading_AndIsKeptOnTheNextSave(string damaged)
    {
        WriteDataFile(FileName, damaged);
        var repository = Repository();

        Assert.Empty(repository.GetAll());
        Assert.True(repository.HasStoredList()); // not a first run
        Assert.Equal(damaged, File.ReadAllText(DataFile(FileName)));
        Assert.False(File.Exists(DataFile(FileName + ".damaged")));

        repository.Add(Chrome);

        Assert.Equal(new[] { Chrome }, repository.GetAll());
        Assert.Equal(damaged, File.ReadAllText(DataFile(FileName + ".damaged")));
    }

    [Fact]
    public void UnusableEntries_AreSkipped_AndKeptInACopyOnTheNextSave()
    {
        const string contents = """
            [
              { "Id": "firefox", "Name": "Mozilla Firefox", "ExecutablePath": "/fake/mozilla/firefox.exe" },
              { "Id": "opera", "Name": "Opera" },
              null
            ]
            """;
        WriteDataFile(FileName, contents);
        var repository = Repository();

        Assert.Equal(new[] { Firefox }, repository.GetAll());

        repository.Add(Chrome);

        Assert.Equal(new[] { Firefox, Chrome }, repository.GetAll());
        Assert.Equal(contents, File.ReadAllText(DataFile(FileName + ".damaged")));
    }

    // ---- Can't be read or written right now (ADR-0032) ----

    [Fact]
    public void FileInUse_IsReported_NotTakenForAnEmptyList()
    {
        var repository = Repository();
        repository.Add(Chrome);

        using (Lock(DataFile(FileName)))
        {
            Assert.Throws<StorageException>(() => repository.GetAll());
            Assert.Throws<StorageException>(() => repository.Add(Firefox));
            Assert.Throws<StorageException>(() => repository.Replace(Chrome with { Name = "Work" }));
            Assert.Throws<StorageException>(() => repository.Remove("chrome"));
        }

        Assert.Equal(new[] { Chrome }, repository.GetAll()); // nothing was lost or changed
    }

    [Fact]
    public void FolderCantBeCreated_ReadingWorks_SavingIsReported()
    {
        BlockDataFolder();
        var repository = Repository(); // the popup must still be able to open

        Assert.Empty(repository.GetAll());
        Assert.Throws<StorageException>(() => repository.Add(Chrome));
    }
}

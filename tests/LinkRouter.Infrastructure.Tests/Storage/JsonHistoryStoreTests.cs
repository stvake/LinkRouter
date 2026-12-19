using LinkRouter.Core.Domain.Suggestion;
using LinkRouter.Infrastructure.Storage;
using Xunit;

namespace LinkRouter.Infrastructure.Tests.Storage;

/// <summary>Unlike the other stores, the history never throws: a failure is "empty" or false.</summary>
public class JsonHistoryStoreTests : StorageTests
{
    private const string FileName = "history.jsonl";

    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, 123, TimeSpan.Zero);
    private static readonly LinkOpenedEvent Github = new("github.com", "chrome", Now);
    private static readonly LinkOpenedEvent Reddit = new("reddit.com", "firefox", Now.AddMinutes(1));

    private JsonHistoryStore Store() => new(DataFolder);

    [Fact]
    public void NothingSavedYet_IsEmpty_AndReadingCreatesNothing()
    {
        Assert.Empty(Store().LoadHistory());
        Assert.False(Directory.Exists(DataFolder));
    }

    [Fact]
    public void AppendedEntries_AreReadBack_InOrder_OnePerLine()
    {
        Assert.True(Store().AppendHistoryEntry(Github));
        Assert.True(Store().AppendHistoryEntry(Reddit));

        Assert.Equal(new[] { Github, Reddit }, Store().LoadHistory());
        Assert.Equal(2, File.ReadAllLines(DataFile(FileName)).Length);
    }

    [Fact]
    public void DamagedLine_IsSkipped_TheOthersAreRead()
    {
        Store().AppendHistoryEntry(Github);
        File.AppendAllText(DataFile(FileName), "{\"Domain\":\"exam\n");
        Store().AppendHistoryEntry(Reddit);

        Assert.Equal(new[] { Github, Reddit }, Store().LoadHistory());
    }

    [Fact]
    public void LineCutOffMidWrite_DoesNotSpoilTheNextEntry()
    {
        Store().AppendHistoryEntry(Github);
        File.AppendAllText(DataFile(FileName), "{\"Domain\":\"exam"); // killed while appending: no line break

        Store().AppendHistoryEntry(Reddit);

        Assert.Equal(new[] { Github, Reddit }, Store().LoadHistory());
    }

    [Fact]
    public void LastLineWithoutALineBreak_IsKept_AndSoIsTheNextEntry()
    {
        // E.g. after editing the file by hand.
        Store().AppendHistoryEntry(Github);
        File.WriteAllText(DataFile(FileName), File.ReadAllText(DataFile(FileName)).TrimEnd());

        Store().AppendHistoryEntry(Reddit);

        Assert.Equal(new[] { Github, Reddit }, Store().LoadHistory());
        Assert.Equal(2, File.ReadAllLines(DataFile(FileName)).Length);
    }

    [Fact]
    public void Replace_KeepsOnlyTheGivenEntries_WithoutACopyOfTheOldOnes()
    {
        Store().AppendHistoryEntry(Github);
        File.AppendAllText(DataFile(FileName), "damaged\n");

        Assert.True(Store().ReplaceHistory(new[] { Reddit }));

        Assert.Equal(new[] { Reddit }, Store().LoadHistory());
        Assert.Single(File.ReadAllLines(DataFile(FileName)));
        Assert.Equal(new[] { DataFile(FileName) }, Directory.GetFiles(DataFolder)); // a copy would keep old history (ADR-0026)
    }

    [Fact]
    public void Replace_WithNothing_ClearsTheHistory()
    {
        Store().AppendHistoryEntry(Github);

        Assert.True(Store().ReplaceHistory(Array.Empty<LinkOpenedEvent>()));

        Assert.Empty(Store().LoadHistory());
    }

    [Fact]
    public void FileInUse_ReadsAsEmpty_AndAppendingFails_WithoutThrowing()
    {
        Store().AppendHistoryEntry(Github);

        using (Lock(DataFile(FileName)))
        {
            Assert.Empty(Store().LoadHistory());
            Assert.False(Store().AppendHistoryEntry(Reddit));
        }

        Assert.Equal(new[] { Github }, Store().LoadHistory());
    }

    [Fact]
    public void FolderCantBeCreated_WritingFails_WithoutThrowing()
    {
        BlockDataFolder();

        Assert.Empty(Store().LoadHistory());
        Assert.False(Store().AppendHistoryEntry(Github));
        Assert.False(Store().ReplaceHistory(new[] { Github }));
    }
}

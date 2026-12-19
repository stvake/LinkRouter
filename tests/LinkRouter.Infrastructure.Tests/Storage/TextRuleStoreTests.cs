using LinkRouter.Core.Application;
using LinkRouter.Infrastructure.Storage;
using Xunit;

namespace LinkRouter.Infrastructure.Tests.Storage;

public class TextRuleStoreTests : StorageTests
{
    private const string FileName = "rules.txt";
    private const string Rules = "host(github.com) -> \"Google Chrome\"";

    private TextRuleStore Store() => new(DataFolder);

    [Fact]
    public void NothingSavedYet_IsEmpty_AndReadingCreatesNothing()
    {
        Assert.Equal("", Store().LoadRulesText());
        Assert.False(Directory.Exists(DataFolder));
    }

    [Fact]
    public void Text_IsKeptExactlyAsWritten()
    {
        const string text = "# мої правила\r\n\r\n  host(a) ->  \"Firefox\"\nnot a rule\n\n";

        Store().SaveRulesText(text);

        Assert.Equal(text, Store().LoadRulesText());
    }

    [Fact]
    public void FileInUse_IsReported_NotTakenForNoRules()
    {
        // Read as "", the settings window would show an empty box and save over the rules.
        Store().SaveRulesText(Rules);

        using (Lock(DataFile(FileName)))
            Assert.Throws<StorageException>(() => Store().LoadRulesText());

        Assert.Equal(Rules, Store().LoadRulesText());
    }

    [Fact]
    public void FailedSave_IsReported_AndKeepsTheOldRules()
    {
        Store().SaveRulesText(Rules);
        Directory.CreateDirectory(DataFile(FileName + ".tmp")); // the temporary file can't be written

        Assert.Throws<StorageException>(() => Store().SaveRulesText("host(b) -> exclude"));

        Assert.Equal(Rules, Store().LoadRulesText());
    }

    [Fact]
    public void TemporaryFileOfAnInterruptedSave_IsOverwritten_AndGoneAfterwards()
    {
        WriteDataFile(FileName + ".tmp", "host(half of a ru, left by a save that was interrupted long ago");

        Store().SaveRulesText(Rules);

        Assert.Equal(Rules, Store().LoadRulesText());
        Assert.False(File.Exists(DataFile(FileName + ".tmp")));
    }

    [Fact]
    public void FolderCantBeCreated_ReadingWorks_SavingIsReported()
    {
        BlockDataFolder();

        Assert.Equal("", Store().LoadRulesText());
        Assert.Throws<StorageException>(() => Store().SaveRulesText(Rules));
    }
}

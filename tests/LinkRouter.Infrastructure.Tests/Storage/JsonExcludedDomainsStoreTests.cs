using LinkRouter.Core.Application;
using LinkRouter.Infrastructure.Storage;
using Xunit;

namespace LinkRouter.Infrastructure.Tests.Storage;

public class JsonExcludedDomainsStoreTests : StorageTests
{
    private const string FileName = "excluded-domains.json";

    private JsonExcludedDomainsStore Store() => new(DataFolder);

    /// <summary>The stored domains in a fixed order: the order in the file has no meaning.</summary>
    private static IEnumerable<string> Sorted(JsonExcludedDomainsStore store) =>
        store.LoadExcludedDomains().Order(StringComparer.Ordinal);

    [Fact]
    public void NothingSavedYet_IsEmpty_AndReadingCreatesNothing()
    {
        Assert.Empty(Store().LoadExcludedDomains());
        Assert.False(Directory.Exists(DataFolder));
    }

    [Fact]
    public void ExcludedDomains_AreReadBack_AndCanBeRemoved()
    {
        Store().SetDomainExcluded("youtube.com", true);
        Store().SetDomainExcluded("reddit.com", true);
        Store().SetDomainExcluded("reddit.com", true); // twice: still one entry
        Assert.Equal(new[] { "reddit.com", "youtube.com" }, Sorted(Store()));

        Store().SetDomainExcluded("reddit.com", false);
        Assert.Equal(new[] { "youtube.com" }, Sorted(Store()));
    }

    [Fact]
    public void DomainsWrittenByHand_AreNormalized_SoTheyMatchLinks_AndCanBeRemoved()
    {
        WriteDataFile(FileName, "[ \"www.YouTube.com\", \"xn--80aikifvh.xn--j1amh\" ]");

        Assert.Equal(new[] { "youtube.com", "приклад.укр" }, Sorted(Store()));

        Store().SetDomainExcluded("приклад.укр", false);

        Assert.Equal(new[] { "youtube.com" }, Sorted(Store()));
        Assert.False(File.Exists(DataFile(FileName + ".damaged"))); // unusual, but not damaged
    }

    [Theory]
    [InlineData("[ \"youtube.com\", ", new string[0])]                     // cut off: nothing can be read
    [InlineData("[ \"youtube.com\", \"  \", null ]", new[] { "youtube.com" })] // blank entries are skipped
    public void DamagedFile_IsReadAsFarAsPossible_AndIsKeptOnTheNextSave(string damaged, string[] readable)
    {
        WriteDataFile(FileName, damaged);

        Assert.Equal(readable, Sorted(Store()));
        Assert.Equal(damaged, File.ReadAllText(DataFile(FileName))); // not changed by reading

        Store().SetDomainExcluded("reddit.com", true);

        Assert.Equal(readable.Prepend("reddit.com"), Sorted(Store()));
        Assert.Equal(damaged, File.ReadAllText(DataFile(FileName + ".damaged")));
    }

    [Fact]
    public void FileInUse_IsReported_NotTakenForAnEmptyList()
    {
        Store().SetDomainExcluded("youtube.com", true);

        using (Lock(DataFile(FileName)))
        {
            Assert.Throws<StorageException>(() => Store().LoadExcludedDomains());
            Assert.Throws<StorageException>(() => Store().SetDomainExcluded("reddit.com", true));
        }

        Assert.Equal(new[] { "youtube.com" }, Sorted(Store()));
    }

    [Fact]
    public void FolderCantBeCreated_ReadingWorks_SavingIsReported()
    {
        BlockDataFolder();

        Assert.Empty(Store().LoadExcludedDomains());
        Assert.Throws<StorageException>(() => Store().SetDomainExcluded("youtube.com", true));
    }
}

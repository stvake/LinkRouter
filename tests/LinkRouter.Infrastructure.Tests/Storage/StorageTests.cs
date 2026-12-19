namespace LinkRouter.Infrastructure.Tests.Storage;

/// <summary>Base for the storage adapters' tests: a data folder that doesn't exist yet, as on a fresh install.</summary>
public abstract class StorageTests : TempFolderTests
{
    protected string DataFolder => Path.Combine(Folder, "data");

    protected string DataFile(string name) => Path.Combine(DataFolder, name);

    /// <summary>Writes a data file as it is, e.g. a damaged one.</summary>
    protected void WriteDataFile(string name, string contents)
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllText(DataFile(name), contents);
    }

    /// <summary>
    /// Makes the data folder impossible to create, on every OS and for every
    /// user: a file already has its name. Stands for a place that isn't writable.
    /// </summary>
    protected void BlockDataFolder() => File.WriteAllText(DataFolder, "");
}

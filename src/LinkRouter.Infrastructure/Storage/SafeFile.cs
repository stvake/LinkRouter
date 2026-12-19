namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// File operations shared by the storage adapters, so that neither a crash
/// mid-write nor a damaged file silently costs the user's data.
/// </summary>
internal static class SafeFile
{
    /// <summary>
    /// Replaces a file's contents in one step: writes a temporary file next to
    /// it, flushes it to disk, then moves it over the original. If the app is
    /// killed (or the power goes) mid-write, the file holds either the old
    /// contents or the new ones, never half of each.
    /// Creates the file's folder if it is missing: the data folder appears with
    /// the first save, so reading never needs a writable folder.
    /// </summary>
    public static void WriteAllTextAtomically(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var tempPath = path + ".tmp";

        using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
        using (var writer = new StreamWriter(stream))
        {
            writer.Write(contents);
            writer.Flush();
            // Without this, the OS may still hold the data in memory when the
            // move below happens; a power cut could then leave an empty file.
            stream.Flush(flushToDisk: true);
        }

        // Same folder, so this is a rename, which the file system does as one step.
        File.Move(tempPath, path, overwrite: true);
    }

    /// <summary>
    /// Keeps a copy of a file that couldn't be fully read, as
    /// <c>&lt;name&gt;.damaged</c> (replacing an older copy), before the file is
    /// overwritten, so whatever was in it can still be recovered by hand.
    /// </summary>
    public static void BackUpDamaged(string path)
    {
        if (File.Exists(path))
            File.Copy(path, path + ".damaged", overwrite: true);
    }
}

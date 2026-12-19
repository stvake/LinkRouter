namespace LinkRouter.Core.Application;

/// <summary>
/// Stored data couldn't be read or written right now: the data folder isn't
/// writable, the disk is full, or another program is using the file. Part of
/// the storage ports' contract (ADR-0032): the adapters throw it instead of
/// the errors of whatever they store the data in, so neither the use cases nor
/// the App depend on the data being in files.
/// Damaged data isn't this: it is read as far as possible (ADR-0015).
/// </summary>
public sealed class StorageException : Exception
{
    public StorageException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}

using LinkRouter.Core.Application;

namespace LinkRouter.Infrastructure.Storage;

/// <summary>
/// Turns the errors of reading and writing files into the
/// <see cref="StorageException"/> that the storage ports promise (ADR-0032).
/// Used by the adapters whose ports report a failure by throwing; the history
/// handles its own errors.
/// </summary>
internal static class StorageErrors
{
    /// <summary>Runs <paramref name="access"/> and returns its result.</summary>
    /// <param name="filePath">The file it reads or writes, for the exception's message.</param>
    public static T Wrap<T>(string filePath, Func<T> access)
    {
        try
        {
            return access();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Couldn't read or write {filePath}.", e);
        }
    }

    /// <summary>The same, for access without a result.</summary>
    public static void Wrap(string filePath, Action access) =>
        Wrap(filePath, () =>
        {
            access();
            return true; // only to fit the other overload
        });
}

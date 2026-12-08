namespace LinkRouter.App.ViewModels;

/// <summary>
/// Runs a change the user made in the settings window, a dialog or the
/// first-run prompt, which Core saves to the data folder. Saving can fail: the
/// folder isn't writable, the disk is full, or a file is in use for a moment.
/// The caller then shows <see cref="FailedMessage"/> as a warning, instead of
/// the app closing with the change lost unnoticed. (What a link click reads
/// or writes is handled in the storage adapters and never throws.)
/// </summary>
internal static class SaveAttempt
{
    public const string FailedMessage = "Couldn't save the change. Is Link Router's data folder writable?";

    /// <returns>True if it was saved; false if the data folder couldn't be written to.</returns>
    public static bool Run(Action save)
    {
        try
        {
            save();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

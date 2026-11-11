using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the user's configured browser list. Kept separate from
/// <see cref="IPreferenceStore"/> because the two change independently: how
/// history is stored can change without touching this.
/// </summary>
public interface IBrowserRepository
{
    IReadOnlyList<Browser> GetAll();

    /// <summary>
    /// Whether a browser list has ever been saved. False on a fresh install;
    /// true once anything was added, even if every browser was removed again.
    /// </summary>
    bool HasStoredList();

    void Add(Browser browser);

    /// <summary>
    /// Replaces the configured browser that has the same id, keeping its place
    /// in the list. Does nothing if no browser has that id.
    /// </summary>
    void Replace(Browser browser);

    void Remove(string browserId);
}

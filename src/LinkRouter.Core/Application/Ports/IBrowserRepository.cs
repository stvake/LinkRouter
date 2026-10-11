using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Application.Ports;

/// <summary>
/// Stores the user's configured browser list. Kept separate from
/// <see cref="IPreferenceStore"/> because the two change independently: how
/// history is stored can change without touching this.
/// </summary>
public interface IBrowserRepository
{
    IReadOnlyList<Browser> GetAll();

    void Add(Browser browser);

    void Remove(string browserId);
}

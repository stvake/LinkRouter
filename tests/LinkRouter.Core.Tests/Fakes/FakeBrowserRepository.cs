using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory list instead of a file.</summary>
public sealed class FakeBrowserRepository : IBrowserRepository
{
    public List<Browser> Browsers { get; } = new();

    /// <summary>Like the real file: set by the first write, and stays set.</summary>
    public bool Stored { get; set; }

    public IReadOnlyList<Browser> GetAll() => Browsers;

    public bool HasStoredList() => Stored;

    public void Add(Browser browser)
    {
        Browsers.Add(browser);
        Stored = true;
    }

    public void Replace(Browser browser)
    {
        var index = Browsers.FindIndex(b => b.Id == browser.Id);
        if (index >= 0)
            Browsers[index] = browser;
        Stored = true;
    }

    public void Remove(string browserId)
    {
        Browsers.RemoveAll(b => b.Id == browserId);
        Stored = true;
    }
}

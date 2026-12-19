using LinkRouter.Core.Application;
using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory list instead of a file.</summary>
public sealed class FakeBrowserRepository : IBrowserRepository
{
    public List<Browser> Browsers { get; } = new();

    /// <summary>A list that can't be saved, e.g. the file is in use: every change throws, like the real repository.</summary>
    public bool FailSaves { get; set; }

    /// <summary>A list that can't be read.</summary>
    public bool FailLoads { get; set; }

    public IReadOnlyList<Browser> GetAll() =>
        FailLoads ? throw new StorageException("The browser list can't be read.") : Browsers;

    public bool HasStoredList() => throw new NotSupportedException();

    public void Add(Browser browser)
    {
        ThrowIfSavesFail();
        Browsers.Add(browser);
    }

    public void Replace(Browser browser)
    {
        ThrowIfSavesFail();
        var index = Browsers.FindIndex(b => b.Id == browser.Id);
        if (index >= 0)
            Browsers[index] = browser;
    }

    public void Remove(string browserId)
    {
        ThrowIfSavesFail();
        Browsers.RemoveAll(b => b.Id == browserId);
    }

    private void ThrowIfSavesFail()
    {
        if (FailSaves)
            throw new StorageException("The browser list can't be saved.");
    }
}

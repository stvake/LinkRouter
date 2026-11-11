using LinkRouter.Core.Application.Ports;
using LinkRouter.Core.Domain.Browsers;

namespace LinkRouter.Core.Tests.Fakes;

/// <summary>In-memory list instead of a file.</summary>
public sealed class FakeBrowserRepository : IBrowserRepository
{
    public List<Browser> Browsers { get; } = new();
    
    public IReadOnlyList<Browser> GetAll() => Browsers;

    public bool HasStoredList() => throw new NotSupportedException();

    public void Add(Browser browser)
    {
        Browsers.Add(browser);
    }

    public void Replace(Browser browser)
    {
        var index = Browsers.FindIndex(b => b.Id == browser.Id);
        if (index >= 0)
            Browsers[index] = browser;
    }

    public void Remove(string browserId)
    {
        Browsers.RemoveAll(b => b.Id == browserId);
    }
}

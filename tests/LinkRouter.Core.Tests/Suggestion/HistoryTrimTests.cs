using LinkRouter.Core.Domain.Suggestion;
using Xunit;

namespace LinkRouter.Core.Tests.Suggestion;

public class HistoryTrimTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static LinkOpenedEvent Choice(string domain, int daysAgo) => new(domain, "chrome", Now.AddDays(-daysAgo));

    [Fact]
    public void MoreThanFiveForADomain_KeepsTheFiveMostRecent_InTheirOriginalOrder()
    {
        // Not in time order, so the times decide, not the positions.
        var history = new[]
        {
            Choice("github.com", 3), Choice("github.com", 7), Choice("github.com", 1),
            Choice("github.com", 6), Choice("github.com", 2), Choice("github.com", 5), Choice("github.com", 4),
        };

        var kept = HistoryTrim.KeepRecent(history);

        Assert.Equal(new[] { history[0], history[2], history[4], history[5], history[6] }, kept); // 7 and 6 days ago dropped
    }

    [Fact]
    public void EachDomain_IsTrimmedOnItsOwn()
    {
        var github = Enumerable.Range(1, 6).Select(day => Choice("github.com", day)).ToList(); // newest first
        var reddit = Choice("reddit.com", 100); // old, but the only one for its domain
        var history = github.Append(reddit).ToList();

        var kept = HistoryTrim.KeepRecent(history);

        Assert.Equal(github.Take(5).Append(reddit), kept);
    }

    [Fact]
    public void FiveOrFewerPerDomain_KeepsEverything()
    {
        var history = Enumerable.Range(1, 5).Select(day => Choice("github.com", day))
            .Append(Choice("reddit.com", 1))
            .ToList();

        Assert.Equal(history, HistoryTrim.KeepRecent(history));
    }

    [Fact]
    public void EmptyHistory_StaysEmpty()
    {
        Assert.Empty(HistoryTrim.KeepRecent(Array.Empty<LinkOpenedEvent>()));
    }
}

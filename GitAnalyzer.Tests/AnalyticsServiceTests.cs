using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.Tests;

public class AnalyticsServiceTests
{
    private readonly AnalyticsService _service = new();

    private List<CommitInfo> MakeCommits(params (string author, int year, int month, int day, int added, int deleted, int files)[] data)
    {
        var list = new List<CommitInfo>();
        foreach (var (author, y, m, d, added, deleted, files) in data)
        {
            list.Add(new CommitInfo
            {
                Sha = Guid.NewGuid().ToString(),
                Author = author,
                Email = $"{author}@test.com",
                Date = new DateTime(y, m, d, 12, 0, 0),
                Message = $"commit {list.Count}",
                AddedLines = added,
                DeletedLines = deleted,
                FilesChanged = files,
                Branch = "main"
            });
        }
        return list;
    }

    [Fact]
    public void CountCommitsByDay_EmptyList_ReturnsEmpty()
    {
        var result = _service.CountCommitsByDay(new List<CommitInfo>());
        Assert.Empty(result);
    }

    [Fact]
    public void CountCommitsByDay_ThreeSameDay_ReturnsOneEntry()
    {
        var commits = MakeCommits(
            ("alice", 2024, 1, 15, 1, 0, 1),
            ("bob", 2024, 1, 15, 2, 0, 1),
            ("alice", 2024, 1, 15, 0, 1, 1)
        );
        var result = _service.CountCommitsByDay(commits);
        Assert.Single(result);
        Assert.Equal(3, result["2024-1-15"]);
    }

    [Fact]
    public void CountCommitsByDay_MultipleDays_ReturnsCorrectCounts()
    {
        var commits = MakeCommits(
            ("a", 2024, 1, 1, 1, 0, 1),
            ("a", 2024, 1, 2, 1, 0, 1),
            ("a", 2024, 1, 1, 1, 0, 1)
        );
        var result = _service.CountCommitsByDay(commits);
        Assert.Equal(2, result.Count);
        Assert.Equal(2, result["2024-1-1"]);
        Assert.Equal(1, result["2024-1-2"]);
    }

    [Fact]
    public void CountCommitsByDayForAuthor_FiltersCorrectly()
    {
        var commits = MakeCommits(
            ("alice", 2024, 1, 1, 1, 0, 1),
            ("bob", 2024, 1, 1, 1, 0, 1),
            ("alice", 2024, 1, 2, 1, 0, 1)
        );
        var result = _service.CountCommitsByDayForAuthor(commits, "alice");
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result["2024-1-1"]);
        Assert.Equal(1, result["2024-1-2"]);
    }

    [Fact]
    public void CountCommitsByDayForAuthor_NoMatch_ReturnsEmpty()
    {
        var commits = MakeCommits(("alice", 2024, 1, 1, 1, 0, 1));
        var result = _service.CountCommitsByDayForAuthor(commits, "nobody");
        Assert.Empty(result);
    }

    [Fact]
    public void GetAuthorStats_MultipleAuthors_AggregatesCorrectly()
    {
        var commits = MakeCommits(
            ("alice", 2024, 1, 1, 10, 2, 3),
            ("alice", 2024, 1, 2, 5, 1, 2),
            ("bob", 2024, 1, 1, 20, 5, 4),
            ("bob", 2024, 1, 3, 0, 10, 1)
        );
        var stats = _service.GetAuthorStats(commits);

        Assert.Equal(2, stats.Count);

        var alice = stats.Find(s => s.Name == "alice");
        Assert.NotNull(alice);
        Assert.Equal(2, alice.CommitCount);
        Assert.Equal(15, alice.AddedLines);
        Assert.Equal(3, alice.DeletedLines);
        Assert.Equal(5, alice.FilesChanged);

        var bob = stats.Find(s => s.Name == "bob");
        Assert.NotNull(bob);
        Assert.Equal(2, bob.CommitCount);
        Assert.Equal(20, bob.AddedLines);
        Assert.Equal(15, bob.DeletedLines);
        Assert.Equal(5, bob.FilesChanged);
    }

    [Fact]
    public void GetAuthorStats_EmptyList_ReturnsEmpty()
    {
        var result = _service.GetAuthorStats(new List<CommitInfo>());
        Assert.Empty(result);
    }

    [Fact]
    public void GetHourlyActivity_DifferentDays_HasCorrectShape()
    {
        // Понедельник = 1, час 10
        var commits = MakeCommits(
            ("a", 2024, 1, 1, 1, 0, 1) // 2024-01-01 was Monday
        );
        var activity = _service.GetHourlyActivity(commits);
        Assert.Equal(7, activity.GetLength(0));
        Assert.Equal(24, activity.GetLength(1));

        var dayOfWeek = (int)commits[0].Date.DayOfWeek;
        var hour = commits[0].Date.Hour;
        Assert.Equal(1, activity[dayOfWeek, hour]);
    }

    [Fact]
    public void GetCodeGrowth_SortedByDate_GrowsCorrectly()
    {
        var commits = MakeCommits(
            ("a", 2024, 1, 1, 10, 0, 1),
            ("a", 2024, 1, 2, 5, 2, 1),
            ("a", 2024, 1, 3, 0, 3, 1)
        );
        var growth = _service.GetCodeGrowth(commits);
        // Дни: 1 => 10, 2 => 10+5-2=13, 3 => 13+0-3=10
        Assert.Equal(10, growth[new DateTime(2024, 1, 1)]);
        Assert.Equal(13, growth[new DateTime(2024, 1, 2)]);
        Assert.Equal(10, growth[new DateTime(2024, 1, 3)]);
    }

    [Fact]
    public void FilterByDate_ReturnsCommitsInRange()
    {
        var commits = MakeCommits(
            ("a", 2024, 1, 1, 1, 0, 1),
            ("a", 2024, 1, 5, 1, 0, 1),
            ("a", 2024, 2, 1, 1, 0, 1)
        );
        var filtered = _service.FilterByDate(commits,
            new DateTime(2024, 1, 2), new DateTime(2024, 1, 31));
        Assert.Single(filtered);
    }

    [Fact]
    public void FilterByAuthor_ReturnsOnlyThatAuthor()
    {
        var commits = MakeCommits(
            ("alice", 2024, 1, 1, 1, 0, 1),
            ("bob", 2024, 1, 1, 1, 0, 1),
            ("alice", 2024, 1, 2, 1, 0, 1)
        );
        var filtered = _service.FilterByAuthor(commits, "alice");
        Assert.Equal(2, filtered.Count);
        Assert.All(filtered, c => Assert.Equal("alice", c.Author));
    }

    [Fact]
    public void GetTopHotspots_EmptyCommits_ReturnsEmpty()
    {
        var result = _service.GetTopHotspots(new List<CommitInfo>(), 5);
        Assert.Empty(result);
    }
}
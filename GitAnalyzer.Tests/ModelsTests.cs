using GitAnalyzer.Models;

namespace GitAnalyzer.Tests;

public class ModelsTests
{
    [Fact]
    public void CommitInfo_TotalLines_SumAddedDeleted()
    {
        var c = new CommitInfo { AddedLines = 10, DeletedLines = 5 };
        Assert.Equal(15, c.TotalLines());
    }

    [Fact]
    public void CommitInfo_ToString_ShortShaAndAuthor()
    {
        var c = new CommitInfo
        {
            Sha = "abc123456789",
            Author = "testuser",
            Date = new DateTime(2024, 6, 15),
            Message = "fix bug"
        };
        var str = c.ToString();
        Assert.Contains("abc1234", str);
        Assert.Contains("testuser", str);
        Assert.Contains("fix bug", str);
    }

    [Fact]
    public void CommitInfo_FullConstructor_SetsAll()
    {
        var date = new DateTime(2024, 3, 10);
        var c = new CommitInfo("sha1", "alice", "a@b.com", date, "msg", 10, 2, 3, "main");
        Assert.Equal("sha1", c.Sha);
        Assert.Equal("alice", c.Author);
        Assert.Equal("a@b.com", c.Email);
        Assert.Equal(date, c.Date);
        Assert.Equal("msg", c.Message);
        Assert.Equal(10, c.AddedLines);
        Assert.Equal(2, c.DeletedLines);
        Assert.Equal(3, c.FilesChanged);
        Assert.Equal("main", c.Branch);
    }

    [Fact]
    public void AuthorStats_Constructor_SetsName()
    {
        var s = new AuthorStats("bob");
        Assert.Equal("bob", s.Name);
        Assert.Equal(0, s.CommitCount);
    }

    [Fact]
    public void AuthorStats_AvgLinesPerCommit_ZeroCommits_ReturnsZero()
    {
        var s = new AuthorStats("bob");
        Assert.Equal(0, s.AvgLinesPerCommit());
    }

    [Fact]
    public void AuthorStats_AvgLinesPerCommit_CalculatesCorrectly()
    {
        var s = new AuthorStats("bob") { CommitCount = 2, AddedLines = 10, DeletedLines = 4 };
        // TotalLines = 14, Avg = 14/2 = 7
        Assert.Equal(7, s.AvgLinesPerCommit());
    }

    [Fact]
    public void FileHotspot_FileName_ReturnsJustFileName()
    {
        var h = new FileHotspot("src/main/code/utils/helper.cs");
        Assert.Equal("helper.cs", h.FileName());
    }

    [Fact]
    public void FileHotspot_FileName_WindowsPath()
    {
        var h = new FileHotspot(@"src\main\code\utils\helper.cs");
        Assert.Equal("helper.cs", h.FileName());
    }

    [Fact]
    public void FileHotspot_FileName_RootFile()
    {
        var h = new FileHotspot("readme.md");
        Assert.Equal("readme.md", h.FileName());
    }

    [Fact]
    public void FileHotspot_TotalChanges_SumAddedDeleted()
    {
        var h = new FileHotspot("f.cs") { AddedLines = 5, DeletedLines = 3 };
        Assert.Equal(8, h.TotalChanges());
    }

    [Fact]
    public void BurnoutReport_Constructor_SetsAuthor()
    {
        var r = new BurnoutReport("alice");
        Assert.Equal("alice", r.Author);
        Assert.NotNull(r.WeeklyStressLevels);
        Assert.NotNull(r.WeekLabels);
        Assert.Empty(r.WeeklyStressLevels);
        Assert.Empty(r.WeekLabels);
        Assert.Equal(0.0, r.OverallScore);
    }

    [Fact]
    public void CodeStory_Constructor_SetsDefaults()
    {
        var s = new CodeStory();
        Assert.NotNull(s.Chapters);
        Assert.Empty(s.Chapters);
    }

    [Fact]
    public void CodeStory_ParamConstructor_SetsTitle()
    {
        var s = new CodeStory("My Project");
        Assert.Equal("My Project", s.Title);
        Assert.NotNull(s.Chapters);
    }

    [Fact]
    public void FileHotspot_DefaultConstructor_InitializesAuthors()
    {
        var h = new FileHotspot();
        Assert.NotNull(h.Authors);
        Assert.Empty(h.Authors);
    }

    [Fact]
    public void AuthorStats_TotalLines_ReturnsSum()
    {
        var s = new AuthorStats { AddedLines = 7, DeletedLines = 3 };
        Assert.Equal(10, s.TotalLines());
    }
}
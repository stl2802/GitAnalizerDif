using GitAnalyzer.Services;

namespace GitAnalyzer.Tests;

public class GitServiceIntegrationTests : IDisposable
{
    private readonly GitService _service = new();

    [Fact]
    public void OpenRepository_ValidPath_ReturnsTrue()
    {
        // Открываем сам тестовый проект (тут есть .git)
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        var result = _service.OpenRepository(repoPath);
        Assert.True(result);
    }

    [Fact]
    public void OpenRepository_InvalidPath_ReturnsFalse()
    {
        var result = _service.OpenRepository("C:\\nonexistent\\path\\to\\repo");
        Assert.False(result);
    }

    [Fact]
    public void GetCommits_AfterOpen_ReturnsCommits()
    {
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        _service.OpenRepository(repoPath);
        var commits = _service.GetCommits();

        Assert.NotEmpty(commits);
        Assert.All(commits, c =>
        {
            Assert.False(string.IsNullOrEmpty(c.Sha));
            Assert.False(string.IsNullOrEmpty(c.Author));
            Assert.NotEqual(default, c.Date);
            Assert.False(string.IsNullOrEmpty(c.Message));
        });
    }

    [Fact]
    public void GetCommits_WithoutOpen_ReturnsEmpty()
    {
        var commits = _service.GetCommits();
        Assert.Empty(commits);
    }

    [Fact]
    public void GetBranches_AfterOpen_ReturnsAtLeastOne()
    {
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        _service.OpenRepository(repoPath);
        var branches = _service.GetBranches();

        Assert.NotEmpty(branches);
    }

    [Fact]
    public void GetDiff_ExistingCommit_ReturnsContent()
    {
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        _service.OpenRepository(repoPath);
        var commits = _service.GetCommits();

        Assert.NotEmpty(commits);
        var sha = commits[0].Sha;
        var diff = _service.GetDiff(sha);

        Assert.False(string.IsNullOrEmpty(diff));
    }

    [Fact]
    public void GetDiff_NonExistentSha_ReturnsErrorMessage()
    {
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        _service.OpenRepository(repoPath);
        var diff = _service.GetDiff("0000000000000000000000000000000000000000");

        Assert.Contains("не найден", diff);
    }

    [Fact]
    public void GetDiff_WithoutOpen_ReturnsErrorMessage()
    {
        var diff = _service.GetDiff("abc123");
        Assert.Contains("не открыт", diff);
    }

    [Fact]
    public void GetCommitsWithDiff_ReturnsCommitsWithStats()
    {
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        _service.OpenRepository(repoPath);
        var commits = _service.GetCommitsWithDiff();

        Assert.NotEmpty(commits);
        Assert.All(commits, c =>
        {
            // Добавленные/удаленные строки могут быть 0 для merge-коммитов
            Assert.True(c.FilesChanged >= 0);
            Assert.True(c.AddedLines >= 0);
            Assert.True(c.DeletedLines >= 0);
        });
    }

    [Fact]
    public void GetCommits_SameAsGetCommitsWithDiff_BasicFields()
    {
        var repoPath = FindGitRoot();
        Assert.NotNull(repoPath);

        _service.OpenRepository(repoPath);
        var plain = _service.GetCommits();
        var withDiff = _service.GetCommitsWithDiff();

        Assert.Equal(plain.Count, withDiff.Count);
        for (int i = 0; i < plain.Count; i++)
        {
            Assert.Equal(plain[i].Sha, withDiff[i].Sha);
            Assert.Equal(plain[i].Author, withDiff[i].Author);
            Assert.Equal(plain[i].Date, withDiff[i].Date);
        }
    }

    public void Dispose()
    {
        _service.Close();
    }

    /// <summary>
    /// Ищем корень git-репозитория, поднимаясь от папки тестов вверх.
    /// </summary>
    private static string? FindGitRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return null;
    }
}
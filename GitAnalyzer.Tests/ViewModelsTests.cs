using GitAnalyzer.ViewModels;
using LibGit2Sharp;

namespace GitAnalyzer.Tests;

public class ViewModelsTests
{
    private static string? GetRepoPath()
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

    private static MainViewModel CreateMainVm(string repoPath)
    {
        var main = new MainViewModel();
        main.OpenRepository(repoPath);
        return main;
    }

    [Fact]
    public void DashboardViewModel_LoadData_FillsStats()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Dashboard.LoadData();

        Assert.True(main.Dashboard.TotalCommits > 0);
        Assert.True(main.Dashboard.TotalAuthors > 0);
        Assert.Equal(repoPath, main.Dashboard.RepoPath);
        Assert.NotEmpty(main.Dashboard.FirstCommit);
        Assert.NotEmpty(main.Dashboard.LastCommit);
    }

    [Fact]
    public void DashboardViewModel_TotalCommits_MatchesGitService()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Dashboard.LoadData();

        var gitCommits = main.GitService.GetCommits();
        Assert.Equal(gitCommits.Count, main.Dashboard.TotalCommits);
    }

    [Fact]
    public void AuthorsViewModel_LoadData_ReturnsAuthors()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Authors.LoadData();

        Assert.NotEmpty(main.Authors.Authors);
        Assert.All(main.Authors.Authors, a =>
        {
            Assert.False(string.IsNullOrEmpty(a.Name));
            Assert.True(a.CommitCount > 0);
        });
    }

    [Fact]
    public void HeatmapViewModel_LoadData_GeneratesItems()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Heatmap.LoadData();

        var commits = main.GitService.GetCommits();
        if (commits.Count > 0)
        {
            Assert.NotEmpty(main.Heatmap.HeatmapItems);
            Assert.All(main.Heatmap.HeatmapItems, item =>
            {
                Assert.False(string.IsNullOrEmpty(item.Color));
                Assert.Contains("commits", item.Tooltip);
            });
        }
    }

    [Fact]
    public void HeatmapViewModel_Colors_AreValid()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Heatmap.LoadData();

        var validColors = new[] { "#4CAF50", "#8BC34A", "#CDDC39", "#FFF9C4", "#1e1e2e" };
        Assert.All(main.Heatmap.HeatmapItems, item =>
        {
            Assert.Contains(item.Color, validColors);
        });
    }

    [Fact]
    public void HeatmapViewModel_FilterByAuthor_Works()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        var commits = main.GitService.GetCommits();

        if (commits.Count == 0) return;
        var firstAuthor = commits[0].Author;

        main.Heatmap.LoadDataForAuthor(firstAuthor);
        Assert.NotEmpty(main.Heatmap.HeatmapItems);
    }

    [Fact]
    public void CommitsViewModel_LoadDiff_ReturnsContent()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Commits.LoadData();

        Assert.NotEmpty(main.Commits.Commits);
        var sha = main.Commits.Commits[0].Sha;

        main.Commits.LoadDiff(sha);
        Assert.False(string.IsNullOrEmpty(main.Commits.DiffContent));
    }

    [Fact]
    public void CommitsViewModel_LoadDiff_NonExistent_ReturnsError()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Commits.LoadDiff("0000000000000000000000000000000000000000");

        Assert.Contains("не найден", main.Commits.DiffContent);
    }

    [Fact]
    public void CommitsViewModel_LoadData_LoadsCommits()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Commits.LoadData();

        Assert.NotEmpty(main.Commits.Commits);
    }

    [Fact]
    public void HotspotsViewModel_LoadData_ReturnsList()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = CreateMainVm(repoPath);
        main.Hotspots.LoadData(10);

        Assert.NotNull(main.Hotspots.Hotspots);
    }

    [Fact]
    public void MainViewModel_OpenRepository_SetsPath()
    {
        var repoPath = GetRepoPath();
        Assert.NotNull(repoPath);

        var main = new MainViewModel();
        var result = main.OpenRepository(repoPath);

        Assert.True(result);
        Assert.Equal(repoPath, main.CurrentRepoPath);
    }

    [Fact]
    public void MainViewModel_OpenRepository_InvalidPath_ReturnsFalse()
    {
        var main = new MainViewModel();
        var result = main.OpenRepository("C:\\nonexistent\\path");

        Assert.False(result);
    }

    [Fact]
    public async Task MainViewModel_RefreshAsync_UpdatesDashboardAfterNewCommit()
    {
        var directory = Directory.CreateTempSubdirectory("gitanalyzer-refresh-");
        var main = new MainViewModel();
        try
        {
            Repository.Init(directory.FullName);
            using var repo = new Repository(directory.FullName);
            var author = new Signature("Test", "test@example.com", DateTimeOffset.UtcNow);
            var filePath = Path.Combine(directory.FullName, "sample.txt");
            File.WriteAllText(filePath, "first\n");
            Commands.Stage(repo, "sample.txt");
            repo.Commit("First commit", author, author);

            Assert.True(await main.OpenRepositoryAsync(directory.FullName));
            Assert.Equal(1, main.Dashboard.TotalCommits);
            Assert.Equal(1, main.Dashboard.TotalAddedLines);

            File.AppendAllText(filePath, "second\n");
            Commands.Stage(repo, "sample.txt");
            var secondCommit = repo.Commit("Second commit", author, author);

            await main.RefreshAsync();
            Assert.False(main.IsLoading);
            Assert.Equal(2, main.Dashboard.TotalCommits);
            Assert.Equal(2, main.Dashboard.TotalAddedLines);
            Assert.Equal(2, main.Dashboard.TotalFiles);
            Assert.Equal(secondCommit.Sha, main.CachedCommits[0].Sha);

            main.Hotspots.LoadData(20);
            var file = Assert.Single(main.Hotspots.Hotspots);
            Assert.Equal("sample.txt", file.FilePath);
            Assert.Equal(2, file.ChangeCount);
            Assert.Equal(2, file.AddedLines);

            await main.RefreshAsync();
            Assert.Equal(2, main.Dashboard.TotalAddedLines);
        }
        finally
        {
            main.GitService.Close();
            foreach (var file in directory.EnumerateFiles("*", SearchOption.AllDirectories))
                file.IsReadOnly = false;
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void MainViewModel_Constructor_InitializesAll()
    {
        var main = new MainViewModel();

        Assert.NotNull(main.GitService);
        Assert.NotNull(main.AnalyticsService);
        Assert.NotNull(main.MlClient);
        Assert.NotNull(main.Dashboard);
        Assert.NotNull(main.Heatmap);
        Assert.NotNull(main.Authors);
        Assert.NotNull(main.Commits);
        Assert.NotNull(main.Hotspots);
        Assert.NotNull(main.Burnout);
        Assert.NotNull(main.CodeStory);
    }
}

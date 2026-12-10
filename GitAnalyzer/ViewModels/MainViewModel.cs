using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify([CallerMemberName] string p = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public int CurrentTabIndex { get; set; } = 0;

        // Сервисы
        public GitService GitService { get; private set; }
        public AnalyticsService AnalyticsService { get; private set; }
        public MlClient MlClient { get; private set; }

        // VM экранов
        public DashboardViewModel Dashboard { get; private set; }
        public HeatmapViewModel Heatmap { get; private set; }
        public AuthorsViewModel Authors { get; private set; }
        public CommitsViewModel Commits { get; private set; }
        public HotspotsViewModel Hotspots { get; private set; }
        public BurnoutViewModel Burnout { get; private set; }
        public CodeStoryViewModel CodeStory { get; private set; }

        private string _currentRepoPath = "";
        public string CurrentRepoPath
        {
            get => _currentRepoPath;
            set { _currentRepoPath = value; Notify(); }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; Notify(); }
        }

        // Кеш коммитов
        public List<CommitInfo> CachedCommits { get; private set; } = new();
        private bool _cacheLoaded;

        public MainViewModel()
        {
            GitService = new GitService();
            AnalyticsService = new AnalyticsService();
            MlClient = new MlClient("http://localhost:8765");

            Dashboard = new DashboardViewModel(this);
            Heatmap = new HeatmapViewModel(this);
            Authors = new AuthorsViewModel(this);
            Commits = new CommitsViewModel(this);
            Hotspots = new HotspotsViewModel(this);
            Burnout = new BurnoutViewModel(this);
            CodeStory = new CodeStoryViewModel(this);
        }

        public async Task InitAsync()
        {
            CurrentTabIndex = 0;
            // Автооткрытие репозитория для отладки
            var repoPath = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(repoPath);
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
                {
                    await OpenRepositoryAsync(dir.FullName);
                    break;
                }
                dir = dir.Parent;
            }
        }

        public bool OpenRepository(string path)
        {
            var commits = ReadRepository(path);
            if (commits == null) return false;
            ApplyRepository(path, commits);
            return true;
        }

        public async Task<bool> OpenRepositoryAsync(string path)
        {
            if (IsLoading) return false;
            IsLoading = true;
            try
            {
                var commits = await Task.Run(() => ReadRepository(path));
                if (commits == null) return false;
                ApplyRepository(path, commits);
                return true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task RefreshAsync()
        {
            if (IsLoading || CurrentRepoPath.Length == 0) return;
            IsLoading = true;
            try
            {
                var commits = await Task.Run(GitService.GetCommitsWithDiff);
                ApplyRepository(CurrentRepoPath, commits);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private List<CommitInfo>? ReadRepository(string path)
        {
            return GitService.OpenRepository(path) ? GitService.GetCommitsWithDiff() : null;
        }

        private void ApplyRepository(string path, List<CommitInfo> commits)
        {
            CachedCommits = commits;
            _cacheLoaded = true;
            CurrentRepoPath = path;
            Dashboard.LoadData();
            Burnout.UpdateAuthors(commits);
            CodeStory.Clear();
        }

        public List<CommitInfo> GetOrLoadCommits()
        {
            if (!_cacheLoaded)
            {
                CachedCommits = GitService.GetCommitsWithDiff();
                _cacheLoaded = true;
            }
            return CachedCommits;
        }

        /// <summary>
        /// Сбросить кеш (например после закрытия репо).
        /// </summary>
        public void InvalidateCache()
        {
            CachedCommits = new List<CommitInfo>();
            _cacheLoaded = false;
            Burnout.UpdateAuthors(CachedCommits);
            CodeStory.Clear();
        }
    }
}

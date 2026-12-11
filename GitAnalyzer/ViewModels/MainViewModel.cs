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
        public IReadOnlyList<GitBranch> AnalysisBranches { get; private set; } = Array.Empty<GitBranch>();
        public GitBranch? SelectedBranch { get; private set; }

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
            MlClient = new MlClient(MlServiceProcess.BaseUrl);

            Dashboard = new DashboardViewModel(this);
            Heatmap = new HeatmapViewModel(this);
            Authors = new AuthorsViewModel(this);
            Commits = new CommitsViewModel(this);
            Hotspots = new HotspotsViewModel(this);
            Burnout = new BurnoutViewModel(this);
            CodeStory = new CodeStoryViewModel(this);
        }

        public bool OpenRepository(string path)
        {
            var history = ReadRepository(path);
            if (history == null) return false;
            ApplyRepository(path, history);
            return true;
        }

        public async Task<bool> OpenRepositoryAsync(string path)
        {
            if (IsLoading) return false;
            IsLoading = true;
            try
            {
                var history = await Task.Run(() => ReadRepository(path));
                if (history == null) return false;
                ApplyRepository(path, history);
                return true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        public Task RefreshAsync() => LoadBranchAsync(SelectedBranch);

        public async Task LoadBranchAsync(GitBranch? branch)
        {
            if (IsLoading || CurrentRepoPath.Length == 0) return;
            IsLoading = true;
            try
            {
                var history = await Task.Run(() => ReadHistory(branch));
                ApplyRepository(CurrentRepoPath, history);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private record RepositoryHistory(List<GitBranch> Branches, GitBranch? SelectedBranch, List<CommitInfo> Commits);

        private RepositoryHistory? ReadRepository(string path)
        {
            return GitService.OpenRepository(path) ? ReadHistory(null) : null;
        }

        private RepositoryHistory ReadHistory(GitBranch? requestedBranch)
        {
            var branches = GitService.GetAnalysisBranches();
            var selected = requestedBranch == null ? null
                : branches.Find(branch => branch.Reference == requestedBranch.Reference);
            selected ??= branches.FirstOrDefault();
            return new RepositoryHistory(branches, selected, GitService.GetCommitsWithDiff(selected?.Reference));
        }

        private void ApplyRepository(string path, RepositoryHistory history)
        {
            CachedCommits = history.Commits;
            _cacheLoaded = true;
            CurrentRepoPath = path;
            UpdateBranches(history.Branches, history.SelectedBranch);
            Dashboard.LoadData();
            Burnout.UpdateAuthors(history.Commits);
            CodeStory.Clear();
        }

        public List<CommitInfo> GetOrLoadCommits()
        {
            if (!_cacheLoaded)
            {
                CachedCommits = GitService.GetCommitsWithDiff(SelectedBranch?.Reference);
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
            UpdateBranches(Array.Empty<GitBranch>(), null);
            Burnout.UpdateAuthors(CachedCommits);
            CodeStory.Clear();
        }

        private void UpdateBranches(IReadOnlyList<GitBranch> branches, GitBranch? selected)
        {
            if (!AnalysisBranches.SequenceEqual(branches))
            {
                AnalysisBranches = branches;
                Notify(nameof(AnalysisBranches));
            }
            SelectedBranch = AnalysisBranches.FirstOrDefault(branch => branch == selected);
            Notify(nameof(SelectedBranch));
        }
    }
}

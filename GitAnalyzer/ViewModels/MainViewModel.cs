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
        private bool _cacheLoading;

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

        public void Init()
        {
            CurrentTabIndex = 0;
            // Автооткрытие репозитория для отладки
            var repoPath = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(repoPath);
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
                {
                    OpenRepository(dir.FullName);
                    Console.WriteLine("Автооткрыт репозиторий: " + dir.FullName);
                    break;
                }
                dir = dir.Parent;
            }
        }

        public bool OpenRepository(string path)
        {
            GitService.Close();
            CachedCommits = new List<CommitInfo>();
            _cacheLoaded = false;
            _cacheLoading = false;
            CurrentRepoPath = "";

            bool ok = GitService.OpenRepository(path);
            if (ok)
            {
                CurrentRepoPath = path;
                Console.WriteLine("Репозиторий открыт: " + path);
                IsLoading = true;

                // Загружаем коммиты с diff
                var commits = GitService.GetCommitsWithDiff();
                CachedCommits = commits;
                _cacheLoaded = true;
                _cacheLoading = false;
                Console.WriteLine($"Загружено {commits.Count} коммитов");

                // Обновляем Dashboard
                Dashboard.LoadData();
                Heatmap.LoadData();
                IsLoading = false;
            }
            return ok;
        }

        public List<CommitInfo> GetOrLoadCommits()
        {
            if (!_cacheLoaded && !_cacheLoading)
            {
                _cacheLoading = true;
                CachedCommits = GitService.GetCommitsWithDiff();
                _cacheLoaded = true;
                _cacheLoading = false;
                Console.WriteLine($"GetOrLoadCommits: {CachedCommits.Count} коммитов");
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
        }
    }
}
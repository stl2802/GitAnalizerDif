using System;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Главный ViewModel. Управляет навигацией между экранами
    /// и держит ссылки на сервисы.
    /// </summary>
    public class MainViewModel
    {
        // Навигация через TabControl
        public int CurrentTabIndex { get; set; } = 0;

        // Сервисы (общие для всех экранов)
        public GitService GitService { get; private set; }
        public AnalyticsService AnalyticsService { get; private set; }
        public MlClient MlClient { get; private set; }

        // ViewModel'ы экранов
        public DashboardViewModel Dashboard { get; private set; }
        public HeatmapViewModel Heatmap { get; private set; }
        public AuthorsViewModel Authors { get; private set; }
        public CommitsViewModel Commits { get; private set; }
        public HotspotsViewModel Hotspots { get; private set; }
        public BurnoutViewModel Burnout { get; private set; }
        public CodeStoryViewModel CodeStory { get; private set; }

        // Текущий открытый репозиторий
        public string CurrentRepoPath { get; set; }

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

        /// <summary>
        /// Инициализация при запуске.
        /// </summary>
        public void Init()
        {
            CurrentTabIndex = 0;
        }

        /// <summary>
        /// Открыть репозиторий и обновить все данные.
        /// </summary>
        public bool OpenRepository(string path)
        {
            bool ok = GitService.OpenRepository(path);
            if (ok)
            {
                CurrentRepoPath = path;
                Console.WriteLine("Репозиторий открыт: " + path);
                // Загружаем данные на всех экранах
                Dashboard.LoadData();
            }
            return ok;
        }
    }
}
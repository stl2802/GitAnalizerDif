using System.Globalization;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public class HeatmapViewModel
    {
        public const int WeekCount = 53;
        public const int DaysPerWeek = 7;
        public const int CellSize = 10;
        public const int CellStep = CellSize + 2;
        public const int PeriodDays = 365;

        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
        private readonly MainViewModel _main;
        private Dictionary<DateTime, List<CommitInfo>> _commitsByDay = new();

        public List<HeatmapItem> HeatmapItems { get; } = new();
        public List<HeatmapMonthLabel> MonthLabels { get; } = new();

        public HeatmapViewModel(MainViewModel main) { _main = main; }

        public void LoadData() => BuildCalendar(_main.GetOrLoadCommits());

        public void LoadDataForAuthor(string author) =>
            BuildCalendar(_main.GetOrLoadCommits().Where(commit => commit.Author == author));

        public IReadOnlyList<CommitInfo> GetCommitsForDay(DateTime date)
        {
            return _commitsByDay.TryGetValue(date.Date, out var commits)
                ? commits
                : Array.Empty<CommitInfo>();
        }

        private void BuildCalendar(IEnumerable<CommitInfo> commits)
        {
            var today = DateTime.Today;
            var firstDate = today.AddDays(1 - PeriodDays);
            int leadingDays = ((int)firstDate.DayOfWeek + 6) % DaysPerWeek;
            _commitsByDay = commits.Where(commit => commit.Date.Date >= firstDate && commit.Date.Date <= today)
                .GroupBy(commit => commit.Date.Date)
                .ToDictionary(day => day.Key, day => day.OrderByDescending(commit => commit.Date).ToList());

            HeatmapItems.Clear();
            MonthLabels.Clear();
            for (int day = 0; day < PeriodDays; day++)
            {
                var date = firstDate.AddDays(day);
                int cell = leadingDays + day;
                int column = cell / DaysPerWeek;
                if (date.Day == 1)
                    MonthLabels.Add(new HeatmapMonthLabel(date.ToString("MMM", Russian), column));

                int count = GetCommitsForDay(date).Count;
                HeatmapItems.Add(new HeatmapItem(date, cell, count, GetColor(count)));
            }
        }

        private static string GetColor(int count) => count switch
        {
            > 10 => "#39d353",
            > 5 => "#26a641",
            > 2 => "#006d32",
            > 0 => "#0e4429",
            _ => "#161B22"
        };
    }
}

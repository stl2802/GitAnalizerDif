using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    public class HeatmapViewModel : INotifyPropertyChanged
    {
        private MainViewModel _main;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify([CallerMemberName] string p = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public ObservableCollection<HeatmapItem> HeatmapItems { get; } = new();
        public ObservableCollection<HeatmapDayLabel> DayLabels { get; } = new();
        public ObservableCollection<HeatmapMonthLabel> MonthLabels { get; } = new();
        public string AuthorFilter { get; set; } = "";

        // Размер клетки
        private const double CellSize = 12;
        private const double Padding = 2;
        private const double Step = CellSize + Padding; // 14

        public double CanvasWidth { get; private set; }
        public double CanvasHeight { get; private set; }

        public HeatmapViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            var commits = _main.GetOrLoadCommits();
            var dayCount = _main.AnalyticsService.CountCommitsByDay(commits);
            BuildHeatmapGrid(dayCount);
        }

        public void LoadDataForAuthor(string author)
        {
            var commits = _main.GetOrLoadCommits();
            var dayCount = _main.AnalyticsService.CountCommitsByDayForAuthor(commits, author);
            BuildHeatmapGrid(dayCount);
        }

        private void BuildHeatmapGrid(Dictionary<string, int> dayCount)
        {
            HeatmapItems.Clear();
            DayLabels.Clear();
            MonthLabels.Clear();

            // Парсим "2024-1-15" → Dictionary<DateTime, int>
            var parsed = new Dictionary<DateTime, int>();
            if (dayCount != null)
            {
                foreach (var kv in dayCount)
                {
                    var parts = kv.Key.Split('-');
                    if (parts.Length == 3 &&
                        int.TryParse(parts[0], out var y) &&
                        int.TryParse(parts[1], out var m) &&
                        int.TryParse(parts[2], out var d))
                    {
                        parsed[new DateTime(y, m, d)] = kv.Value;
                    }
                }
            }

            var today = DateTime.Today;
            var oneYearAgo = today.AddYears(-1);
            var start = oneYearAgo;
            while (start.DayOfWeek != DayOfWeek.Monday)
                start = start.AddDays(-1);

            int totalWeeks = 53;

            // Габариты Canvas
            CanvasWidth = totalWeeks * Step + 10;
            CanvasHeight = 7 * Step;
            Notify(nameof(CanvasWidth));
            Notify(nameof(CanvasHeight));

            // Подписи дней (Пн, Ср, Пт)
            DayLabels.Add(new HeatmapDayLabel { Label = "Пн", Y = 0 * Step });
            DayLabels.Add(new HeatmapDayLabel { Label = "Ср", Y = 2 * Step });
            DayLabels.Add(new HeatmapDayLabel { Label = "Пт", Y = 4 * Step });

            // Подписи месяцев
            var addedMonths = new HashSet<string>();
            for (int w = 0; w < totalWeeks; w++)
            {
                var weekStart = start.AddDays(w * 7);
                for (int d = 0; d < 7; d++)
                {
                    var dt = weekStart.AddDays(d);
                    if (dt > today) break;
                    string key = $"{dt.Year}-{dt.Month}";
                    if (!addedMonths.Contains(key))
                    {
                        addedMonths.Add(key);
                        MonthLabels.Add(new HeatmapMonthLabel { Label = dt.ToString("MMM"), X = w * Step });
                        break;
                    }
                }
            }

            // Клетки
            for (int w = 0; w < totalWeeks; w++)
            {
                var weekStart = start.AddDays(w * 7);
                for (int dayOfWeek = 0; dayOfWeek < 7; dayOfWeek++)
                {
                    var dt = weekStart.AddDays(dayOfWeek);

                    // Будущие даты — пропускаем
                    if (dt > today) continue;

                    // Маппинг дня недели: Пн=0, ..., Вс=6
                    int row;
                    switch (dt.DayOfWeek)
                    {
                        case DayOfWeek.Monday:    row = 0; break;
                        case DayOfWeek.Tuesday:   row = 1; break;
                        case DayOfWeek.Wednesday: row = 2; break;
                        case DayOfWeek.Thursday:  row = 3; break;
                        case DayOfWeek.Friday:    row = 4; break;
                        case DayOfWeek.Saturday:  row = 5; break;
                        case DayOfWeek.Sunday:    row = 6; break;
                        default:                  row = 0; break;
                    }

                    int count = parsed.TryGetValue(dt, out int v) ? v : 0;
                    string color = count == 0 ? "#161B22" : GetColor(count);

                    HeatmapItems.Add(new HeatmapItem
                    {
                        Color = color,
                        Tooltip = $"{dt:dd.MM.yyyy}: {count} commits",
                        X = w * Step,
                        Y = row * Step
                    });
                }
            }
        }

        private static string GetColor(int count)
        {
            return count switch
            {
                > 10 => "#39d353",
                > 5  => "#26a641",
                > 2  => "#006d32",
                _    => "#0e4429"
            };
        }
    }
}
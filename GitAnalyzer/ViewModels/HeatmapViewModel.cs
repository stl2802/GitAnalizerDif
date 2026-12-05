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

        public ObservableCollection<HeatmapRow> Rows { get; } = new();
        private static readonly string[] DayNames = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };

        public HeatmapViewModel(MainViewModel main)
        {
            _main = main;
            for (int i = 0; i < 7; i++)
                Rows.Add(new HeatmapRow { DayName = DayNames[i] });
        }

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
            foreach (var row in Rows)
                row.Cells.Clear();
            MonthLabels.Clear();

            if (dayCount == null || dayCount.Count == 0) return;

            // Парсим ключи "2024-1-15" → DateTime
            var parsed = new Dictionary<DateTime, int>();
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
            if (parsed.Count == 0) return;

            var dates = parsed.Keys.OrderBy(x => x).ToList();
            var minDate = dates[0];
            var maxDate = dates[^1];

            // Отступаем до Пн и Вс
            var start = minDate;
            while (start.DayOfWeek != DayOfWeek.Monday)
                start = start.AddDays(-1);

            var end = maxDate;
            while (end.DayOfWeek != DayOfWeek.Sunday)
                end = end.AddDays(1);

            // Месяцы
            var addedMonths = new HashSet<string>();
            for (var dt = start; dt <= end; dt = dt.AddDays(1))
            {
                string key = $"{dt.Year}-{dt.Month}";
                if (!addedMonths.Contains(key))
                {
                    addedMonths.Add(key);
                    MonthLabels.Add(new HeatmapMonthLabel { Label = dt.ToString("MMM") });
                }
            }

            int maxCount = parsed.Values.Max();
            if (maxCount < 1) maxCount = 1;

            // Заполняем строки — Пн=0, Вс=6
            for (var dt = start; dt <= end; dt = dt.AddDays(1))
            {
                int rowIdx = (int)dt.DayOfWeek == 0 ? 6 : (int)dt.DayOfWeek - 1;

                int count = parsed.TryGetValue(dt, out int v) ? v : 0;
                string color = count == 0 ? "#2a2a3e" : GetColor(count, maxCount);

                Rows[rowIdx].Cells.Add(new HeatmapItem
                {
                    Color = color,
                    Tooltip = $"{dt:dd.MM.yyyy}: {count} commits"
                });
            }
        }

        private static string GetColor(int count, int maxCount)
        {
            double intensity = (double)count / maxCount;
            return intensity switch
            {
                > 0.8 => "#4CAF50",
                > 0.5 => "#8BC34A",
                > 0.2 => "#CDDC39",
                _ => "#FFF9C4"
            };
        }
    }
}
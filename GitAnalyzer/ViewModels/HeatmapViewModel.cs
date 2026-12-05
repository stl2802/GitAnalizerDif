using System;
using System.Collections.Generic;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Тепловая карта" — активность по дням.
    /// </summary>
    public class HeatmapViewModel
    {
        private MainViewModel _main;
        public Dictionary<string, int> DayCount { get; private set; }
public List<HeatmapItem> HeatmapItems { get; private set; } = new();
        public string AuthorFilter { get; set; } = "";

        public HeatmapViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            var commits = _main.GitService.GetCommits();
            DayCount = _main.AnalyticsService.CountCommitsByDay(commits);
            BuildHeatmapItems();
        }

        public void LoadDataForAuthor(string author)
        {
            var commits = _main.GitService.GetCommits();
            DayCount = _main.AnalyticsService.CountCommitsByDayForAuthor(commits, author);
            BuildHeatmapItems();
        }

        private void BuildHeatmapItems()
        {
            HeatmapItems.Clear();
            if (DayCount == null || DayCount.Count == 0) return;

            int maxCount = 1;
            foreach (var kv in DayCount)
                if (kv.Value > maxCount) maxCount = kv.Value;

            foreach (var kv in DayCount)
            {
                var intensity = (double)kv.Value / maxCount;
                var color = intensity switch
                {
                    > 0.8 => "#4CAF50",
                    > 0.5 => "#8BC34A",
                    > 0.2 => "#CDDC39",
                    _ => "#FFF9C4"
                };

                HeatmapItems.Add(new HeatmapItem
                {
                    Color = color,
                    Tooltip = $"{kv.Key}: {kv.Value} commits"
                });
            }
        }
    }
}
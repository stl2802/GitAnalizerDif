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

        public HeatmapViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            var commits = _main.GitService.GetCommits();
            DayCount = _main.AnalyticsService.CountCommitsByDay(commits);
        }

        public void LoadDataForAuthor(string author)
        {
            var commits = _main.GitService.GetCommits();
            DayCount = _main.AnalyticsService.CountCommitsByDayForAuthor(commits, author);
        }
    }
}
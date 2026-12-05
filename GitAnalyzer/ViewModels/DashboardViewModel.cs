using System;
using System.Collections.Generic;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Дашборд" — общая статистика репозитория.
    /// </summary>
    public class DashboardViewModel
    {
        private MainViewModel _main;

        public int TotalCommits { get; set; }
        public int TotalAuthors { get; set; }
        public int TotalFiles { get; set; }
        public int TotalAddedLines { get; set; }
        public int TotalDeletedLines { get; set; }
        public string RepoPath { get; set; }

        public DashboardViewModel(MainViewModel main)
        {
            _main = main;
        }

        /// <summary>
        /// Загрузить статистику из репозитория.
        /// </summary>
        public void LoadData()
        {
            // TODO: получить коммиты через _main.GitService.GetCommitsWithDiff()
            // и посчитать общие метрики
        }
    }
}
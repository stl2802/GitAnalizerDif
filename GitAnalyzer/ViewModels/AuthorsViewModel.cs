using System;
using System.Collections.Generic;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Авторы" — статистика по каждому автору.
    /// </summary>
    public class AuthorsViewModel
    {
        private MainViewModel _main;
        public List<AuthorStats> Authors { get; private set; }

        public AuthorsViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            var commits = _main.GitService.GetCommits();
            Authors = _main.AnalyticsService.GetAuthorStats(commits);
        }
    }
}
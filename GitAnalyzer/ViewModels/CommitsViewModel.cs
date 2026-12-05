using System;
using System.Collections.Generic;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Коммиты" — история коммитов и diff.
    /// </summary>
    public class CommitsViewModel
    {
        private MainViewModel _main;
        public List<CommitInfo> Commits { get; private set; }

        public CommitsViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            Commits = _main.GitService.GetCommitsWithDiff();
        }

        /// <summary>
        /// Получить diff для выбранного коммита.
        /// </summary>
        public string GetDiff(string sha)
        {
            return _main.GitService.GetDiff(sha);
        }
    }
}
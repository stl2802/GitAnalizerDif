using System;
using System.Linq;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    public class DashboardViewModel
    {
        private MainViewModel _main;

        public int TotalCommits { get; set; }
        public int TotalAuthors { get; set; }
        public int TotalFiles { get; set; }
        public int TotalAddedLines { get; set; }
        public int TotalDeletedLines { get; set; }
        public string RepoPath { get; set; } = "";
        public string FirstCommit { get; set; } = "";
        public string LastCommit { get; set; } = "";
        public string MlStatus { get; set; } = "ML сервис: не проверен";

        public DashboardViewModel(MainViewModel main)
        {
            _main = main;
        }

        public void LoadData()
        {
            var commits = _main.GitService.GetCommitsWithDiff();
            RepoPath = _main.CurrentRepoPath ?? "";

            TotalCommits = commits.Count;

            var authors = commits
                .Select(c => c.Author)
                .Distinct()
                .ToList();
            TotalAuthors = authors.Count;

            TotalAddedLines = commits.Sum(c => c.AddedLines);
            TotalDeletedLines = commits.Sum(c => c.DeletedLines);
            TotalFiles = commits.Sum(c => c.FilesChanged);

            if (commits.Count > 0)
            {
                FirstCommit = commits.Min(c => c.Date).ToString("dd.MM.yyyy");
                LastCommit = commits.Max(c => c.Date).ToString("dd.MM.yyyy");
            }

            MlStatus = _main.MlClient.IsAvailable()
                ? "ML сервис: доступен"
                : "ML сервис: недоступен (работаем без ML)";
        }
    }
}
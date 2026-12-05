using System;
using System.Linq;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;
using GitAnalyzer.Services;

namespace GitAnalyzer.ViewModels
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        private MainViewModel _main;

        public event PropertyChangedEventHandler? PropertyChanged;

        private int _totalCommits;
        private int _totalAuthors;
        private int _totalFiles;
        private int _totalAddedLines;
        private int _totalDeletedLines;
        private string _repoPath = "";
        private string _firstCommit = "";
        private string _lastCommit = "";
        private string _mlStatus = "ML сервис: не проверен";

        public int TotalCommits { get => _totalCommits; set { _totalCommits = value; Notify(); } }
        public int TotalAuthors { get => _totalAuthors; set { _totalAuthors = value; Notify(); } }
        public int TotalFiles { get => _totalFiles; set { _totalFiles = value; Notify(); } }
        public int TotalAddedLines { get => _totalAddedLines; set { _totalAddedLines = value; Notify(); } }
        public int TotalDeletedLines { get => _totalDeletedLines; set { _totalDeletedLines = value; Notify(); } }
        public string RepoPath { get => _repoPath; set { _repoPath = value; Notify(); } }
        public string FirstCommit { get => _firstCommit; set { _firstCommit = value; Notify(); } }
        public string LastCommit { get => _lastCommit; set { _lastCommit = value; Notify(); } }
        public string MlStatus { get => _mlStatus; set { _mlStatus = value; Notify(); } }

        private void Notify([CallerMemberName] string prop = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
        }

        public DashboardViewModel(MainViewModel main)
        {
            _main = main;
        }

        public void LoadData()
        {
            var commits = _main.GetOrLoadCommits();
            RepoPath = _main.CurrentRepoPath ?? "";

            TotalCommits = commits.Count;
            TotalAuthors = commits.Select(c => c.Author).Distinct().Count();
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
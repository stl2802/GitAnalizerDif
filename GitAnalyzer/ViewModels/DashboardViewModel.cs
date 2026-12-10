using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GitAnalyzer.ViewModels
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        private readonly MainViewModel _main;
        private bool _checkingMlStatus;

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
            var authors = new HashSet<string>();
            int added = 0, deleted = 0, files = 0;
            DateTime first = DateTime.MaxValue, last = DateTime.MinValue;

            foreach (var commit in commits)
            {
                authors.Add(commit.Author);
                added += commit.AddedLines;
                deleted += commit.DeletedLines;
                files += commit.FilesChanged;
                if (commit.Date < first) first = commit.Date;
                if (commit.Date > last) last = commit.Date;
            }

            RepoPath = _main.CurrentRepoPath;
            TotalCommits = commits.Count;
            TotalAuthors = authors.Count;
            TotalAddedLines = added;
            TotalDeletedLines = deleted;
            TotalFiles = files;
            FirstCommit = commits.Count == 0 ? "" : first.ToString("dd.MM.yyyy");
            LastCommit = commits.Count == 0 ? "" : last.ToString("dd.MM.yyyy");
        }

        public async Task CheckMlStatusAsync()
        {
            if (_checkingMlStatus) return;

            _checkingMlStatus = true;
            try
            {
                MlStatus = await _main.MlClient.IsAvailableAsync()
                    ? "ML сервис: доступен"
                    : "ML сервис: недоступен (работаем без ML)";
            }
            finally
            {
                _checkingMlStatus = false;
            }
        }
    }
}

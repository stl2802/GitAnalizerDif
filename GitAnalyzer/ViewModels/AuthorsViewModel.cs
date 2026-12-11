using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public class AuthorsViewModel : INotifyPropertyChanged
    {
        private readonly MainViewModel _main;
        private List<CommitInfo> _commits = new();
        private string _repositoryPath = "";
        private AuthorStats? _selectedAuthor;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify([CallerMemberName] string p = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public ObservableCollection<AuthorStats> Authors { get; } = new();
        public IReadOnlyList<FileHotspot> FrequentFiles { get; private set; } = Array.Empty<FileHotspot>();
        public bool HasSelection => SelectedAuthor != null;
        public bool HasNoFiles => HasSelection && FrequentFiles.Count == 0;
        public double CommitShare => _commits.Count > 0
            ? (double)(SelectedAuthor?.CommitCount ?? 0) / _commits.Count
            : 0;

        public AuthorStats? SelectedAuthor
        {
            get => _selectedAuthor;
            set
            {
                if (_selectedAuthor == value) return;
                _selectedAuthor = value;
                FrequentFiles = value == null
                    ? Array.Empty<FileHotspot>()
                    : _main.AnalyticsService.GetTopHotspots(
                        _main.AnalyticsService.FilterByAuthor(_commits, value.Name), 10);
                Notify();
                Notify(nameof(CommitShare));
                Notify(nameof(FrequentFiles));
                Notify(nameof(HasSelection));
                Notify(nameof(HasNoFiles));
            }
        }

        public AuthorsViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            var commits = _main.GetOrLoadCommits();
            if (ReferenceEquals(commits, _commits)) return;

            var previousAuthor = _repositoryPath == _main.CurrentRepoPath ? SelectedAuthor?.Name : null;
            _repositoryPath = _main.CurrentRepoPath;
            _commits = commits;
            SelectedAuthor = null;
            Authors.Clear();
            foreach (var author in _main.AnalyticsService.GetAuthorStats(commits))
                Authors.Add(author);
            SelectedAuthor = Authors.FirstOrDefault(author => author.Name == previousAuthor);
        }
    }
}

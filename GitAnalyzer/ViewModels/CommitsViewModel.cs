using System.ComponentModel;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public class CommitsViewModel : INotifyPropertyChanged
    {
        private MainViewModel _main;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify([CallerMemberName] string p = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public IReadOnlyList<CommitInfo> Commits { get; private set; } = Array.Empty<CommitInfo>();

        private string _diffContent = "";
        public string DiffContent { get => _diffContent; set { _diffContent = value; Notify(); } }

        public CommitsViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            var commits = _main.GetOrLoadCommits();
            if (ReferenceEquals(Commits, commits)) return;
            Commits = commits;
            DiffContent = "";
            Notify(nameof(Commits));
        }

        public void LoadDiff(string sha)
        {
            DiffContent = _main.GitService.GetDiff(sha);
        }
    }
}

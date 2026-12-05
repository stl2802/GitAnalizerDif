using System.Collections.ObjectModel;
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

        public ObservableCollection<CommitInfo> Commits { get; } = new();

        private string _diffContent = "";
        public string DiffContent { get => _diffContent; set { _diffContent = value; Notify(); } }

        public CommitsViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            Commits.Clear();
            foreach (var c in _main.GetOrLoadCommits())
                Commits.Add(c);
            DiffContent = "";
        }

        public void LoadDiff(string sha)
        {
            DiffContent = _main.GitService.GetDiff(sha);
        }
    }
}

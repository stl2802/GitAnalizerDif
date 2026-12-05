using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public class AuthorsViewModel : INotifyPropertyChanged
    {
        private MainViewModel _main;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify([CallerMemberName] string p = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public ObservableCollection<AuthorStats> Authors { get; } = new();

        public AuthorsViewModel(MainViewModel main) { _main = main; }

        public void LoadData()
        {
            Authors.Clear();
            foreach (var a in _main.AnalyticsService.GetAuthorStats(_main.GetOrLoadCommits()))
                Authors.Add(a);
        }
    }
}

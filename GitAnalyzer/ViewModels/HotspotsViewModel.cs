using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public class HotspotsViewModel : INotifyPropertyChanged
    {
        private MainViewModel _main;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify([CallerMemberName] string p = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public ObservableCollection<FileHotspot> Hotspots { get; } = new();

        public HotspotsViewModel(MainViewModel main) { _main = main; }

        public void LoadData(int topN)
        {
            Hotspots.Clear();
            foreach (var h in _main.AnalyticsService.GetTopHotspots(_main.GetOrLoadCommits(), topN))
                Hotspots.Add(h);
        }
    }
}

using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Controls;
using Avalonia.Interactivity;
using GitAnalyzer.Models;
using GitAnalyzer.ViewModels;

namespace GitAnalyzer.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private async void OnOpenRepoClick(object? sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Select Git Repository"
            };

            var result = await dialog.ShowAsync(this);
            if (!string.IsNullOrEmpty(result))
            {
                if (DataContext is MainViewModel vm)
                {
                    vm.OpenRepository(result);
                    // Если уже на Dashboard — индекс 0 не стреляет OnTabChanged, обновляем вручную
                    if (MainTabs.SelectedIndex != 0)
                        MainTabs.SelectedIndex = 0;
                }
            }
        }

        private void OnExitClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SetupShortcuts()
        {
            var hotkeys = new (Key key, KeyModifiers mods, EventHandler<KeyEventArgs> handler)[]
            {
                (Key.O, KeyModifiers.Control, (_, _) => OnOpenRepoClick(null!, null!)),
                (Key.R, KeyModifiers.Control, (_, _) => OnRefreshClick(null!, null!)),
                (Key.Q, KeyModifiers.Control, (_, _) => OnExitClick(null!, null!)),
                (Key.F1, KeyModifiers.None, (_, _) => OnAboutClick(null!, null!)),
                (Key.F5, KeyModifiers.None, (_, _) => OnRefreshClick(null!, null!)),
                (Key.D1, KeyModifiers.Control, (_, _) => SwitchTab(0)),
                (Key.D2, KeyModifiers.Control, (_, _) => SwitchTab(1)),
                (Key.D3, KeyModifiers.Control, (_, _) => SwitchTab(2)),
                (Key.D4, KeyModifiers.Control, (_, _) => SwitchTab(3)),
                (Key.D5, KeyModifiers.Control, (_, _) => SwitchTab(4)),
                (Key.D6, KeyModifiers.Control, (_, _) => SwitchTab(5)),
                (Key.D7, KeyModifiers.Control, (_, _) => SwitchTab(6)),
                (Key.Delete, KeyModifiers.None, (_, _) => OnCloseRepoClick(null!, null!)),
            };

            foreach (var (key, mods, handler) in hotkeys)
            {
                KeyBindings.Add(new KeyBinding
                {
                    Gesture = new KeyGesture(key, mods),
                    Command = new RelayCommand(() => handler(null!, null!))
                });
            }
        }

        private void SwitchTab(int index)
        {
            if (DataContext is MainViewModel vm && index >= 0 && index < MainTabs.ItemCount)
                MainTabs.SelectedIndex = index;
        }

        private void OnCloseRepoClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.GitService.Close();
                vm.CurrentRepoPath = "";
                vm.InvalidateCache();
                vm.Dashboard.LoadData();
            }
        }

        private void OnRefreshClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.InvalidateCache();
                vm.GetOrLoadCommits();
                var tab = MainTabs.SelectedItem as TabItem;
                switch (tab?.Header?.ToString())
                {
                    case "Dashboard": vm.Dashboard.LoadData(); break;
                    case "Commits": vm.Commits.LoadData(); break;
                    case "Authors": vm.Authors.LoadData(); break;
                    case "Hotspots": vm.Hotspots.LoadData(20); break;
                    case "Heatmap": vm.Heatmap.LoadData(); break;
                }
            }
        }

        private async void OnAboutClick(object? sender, RoutedEventArgs e)
        {
            var about = new AboutWindow();
            await about.ShowDialog(this);
        }

        private void OnTabChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            if (e.AddedItems.Count == 0) return;
            if (vm.IsLoading) return;

            var tab = e.AddedItems[0] as TabItem;
            switch (tab?.Header?.ToString())
            {
                case "Dashboard": vm.Dashboard.LoadData(); break;
                case "Commits": vm.Commits.LoadData(); break;
                case "Authors": vm.Authors.LoadData(); break;
                case "Hotspots": vm.Hotspots.LoadData(20); break;
                case "Heatmap": vm.Heatmap.LoadData(); break;
            }
        }
private void OnCommitSelected(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            if (e.AddedItems.Count == 0) return;

            if (e.AddedItems[0] is GitAnalyzer.Models.CommitInfo commit)
                vm.Commits.LoadDiff(commit.Sha);
        }

        private void OnBurnoutClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.Burnout.Analyze("");
        }

        private void OnCodeStoryClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
                vm.CodeStory.Generate();
        }
    }
}
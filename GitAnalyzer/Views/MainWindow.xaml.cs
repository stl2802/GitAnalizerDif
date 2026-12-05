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
                }
            }
        }

        private void OnExitClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnTabChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            if (e.AddedItems.Count == 0) return;

            var tab = e.AddedItems[0] as TabItem;
            var header = tab?.Header?.ToString();

            switch (header)
            {
                case "Dashboard":
                    vm.Dashboard.LoadData();
                    RefreshBindings();
                    break;
                case "Commits":
                    vm.Commits.LoadData();
                    RefreshBindings();
                    break;
                case "Authors":
                    vm.Authors.LoadData();
                    RefreshBindings();
                    break;
                case "Hotspots":
                    vm.Hotspots.LoadData(20);
                    RefreshBindings();
                    break;
                case "Heatmap":
                    vm.Heatmap.LoadData();
                    RefreshBindings();
                    break;
            }
        }
private void OnCommitSelected(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            if (e.AddedItems.Count == 0) return;

            if (e.AddedItems[0] is GitAnalyzer.Models.CommitInfo commit)
            {
                vm.Commits.LoadDiff(commit.Sha);
                RefreshBindings();
            }
        }

        private void OnBurnoutClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.Burnout.Analyze("");
                RefreshBindings();
            }
        }

        private void OnCodeStoryClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.CodeStory.Generate();
                RefreshBindings();
            }
        }

        private void RefreshBindings()
        {
            // Переустанавливаем DataContext чтобы обновить все привязки
            var dc = DataContext;
            DataContext = null;
            DataContext = dc;
        }
    }
}
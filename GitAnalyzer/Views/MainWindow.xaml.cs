using Avalonia;
using Avalonia.Input;
using Avalonia.Styling;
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
            Opened += OnWindowOpened;
        }

        private async void OnWindowOpened(object? sender, EventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            var mlCheck = vm.Dashboard.CheckMlStatusAsync();
            await vm.InitAsync();
            LoadSelectedTab(vm);
            await mlCheck;
        }

        private async void OnOpenRepoClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading) return;
            var dialog = new OpenFolderDialog
            {
                Title = "Select Git Repository"
            };

            var result = await dialog.ShowAsync(this);
            if (string.IsNullOrEmpty(result) || vm.IsLoading) return;
            if (await vm.OpenRepositoryAsync(result))
                MainTabs.SelectedIndex = 0;
            else
                LoadSelectedTab(vm);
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
            if (DataContext is MainViewModel vm && !vm.IsLoading)
            {
                vm.GitService.Close();
                vm.CurrentRepoPath = "";
                vm.InvalidateCache();
                vm.Dashboard.LoadData();
                LoadSelectedTab(vm);
            }
        }

        private async void OnRefreshClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading) return;
            var mlCheck = vm.Dashboard.CheckMlStatusAsync();
            await vm.RefreshAsync();
            LoadSelectedTab(vm);
            await mlCheck;
        }

        private async void OnAboutClick(object? sender, RoutedEventArgs e)
        {
            var about = new AboutWindow();
            await about.ShowDialog(this);
        }

        private void OnToggleThemeClick(object? sender, RoutedEventArgs e)
        {
            if (Application.Current == null) return;
            bool isDark = Application.Current.RequestedThemeVariant == ThemeVariant.Dark;
            Application.Current.RequestedThemeVariant = isDark ? ThemeVariant.Light : ThemeVariant.Dark;

            // Обновляем цвета StatCard в ресурсах приложения
            var newBg = isDark
                ? new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb(255, 255, 255))
                : new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb(30, 30, 46));
            var newBorder = isDark
                ? new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb(208, 208, 208))
                : new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb(49, 50, 68));

            if (Application.Current.Resources.TryGetResource("StatCardBackground", null, out _))
                Application.Current.Resources["StatCardBackground"] = newBg;
            if (Application.Current.Resources.TryGetResource("StatCardBorder", null, out _))
                Application.Current.Resources["StatCardBorder"] = newBorder;
        }

        private void OnTabChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            if (e.Source != MainTabs || vm.IsLoading) return;
            LoadSelectedTab(vm);
        }

        private void LoadSelectedTab(MainViewModel vm)
        {
            var tab = MainTabs.SelectedItem as TabItem;
            switch (tab?.Header?.ToString())
            {
                case "Commits": vm.Commits.LoadData(); break;
                case "Authors": vm.Authors.LoadData(); break;
                case "Hotspots": vm.Hotspots.LoadData(20); break;
                case "Heatmap":
                    RenderHeatmap(vm);
                    break;
            }
        }

        private void OnCommitSelected(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading) return;
            if (e.AddedItems.Count == 0) return;

            if (e.AddedItems[0] is GitAnalyzer.Models.CommitInfo commit)
                vm.Commits.LoadDiff(commit.Sha);
        }

        private async void OnBurnoutClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm && !vm.IsLoading)
                await vm.Burnout.AnalyzeAsync();
        }

        private async void OnCodeStoryClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm && !vm.IsLoading)
                await vm.CodeStory.GenerateAsync();
        }

        private Border[] _heatmapCells = Array.Empty<Border>();

        private void RenderHeatmap(MainViewModel vm)
        {
            if (_heatmapCells.Length == 0)
                CreateHeatmapCells();

            vm.Heatmap.LoadData();
            foreach (var cell in _heatmapCells)
                cell.IsVisible = false;

            var brushes = new Dictionary<string, Avalonia.Media.IBrush>();
            foreach (var item in vm.Heatmap.HeatmapItems)
            {
                if (!brushes.TryGetValue(item.Color, out var brush))
                {
                    brush = Avalonia.Media.Brush.Parse(item.Color);
                    brushes.Add(item.Color, brush);
                }
                var cell = _heatmapCells[item.CellIndex];
                cell.Background = brush;
                ToolTip.SetTip(cell, item.Tooltip);
                cell.IsVisible = true;
            }

            HeatmapMonthCanvas.Children.Clear();
            foreach (var month in vm.Heatmap.MonthLabels)
            {
                var label = new TextBlock { Text = month.Label, FontSize = 10 };
                Canvas.SetLeft(label, month.Column * HeatmapViewModel.CellStep);
                HeatmapMonthCanvas.Children.Add(label);
            }
        }

        private void CreateHeatmapCells()
        {
            const int rows = HeatmapViewModel.DaysPerWeek;
            const int columns = HeatmapViewModel.WeekCount;
            const int step = HeatmapViewModel.CellStep;
            HeatmapRootCanvas.Width = columns * step;
            HeatmapRootCanvas.Height = rows * step;
            HeatmapMonthCanvas.Width = columns * step + 24;

            _heatmapCells = new Border[rows * columns];
            for (int index = 0; index < _heatmapCells.Length; index++)
            {
                var cell = new Border
                {
                    Width = HeatmapViewModel.CellSize,
                    Height = HeatmapViewModel.CellSize
                };
                Canvas.SetLeft(cell, index / rows * step + 1);
                Canvas.SetTop(cell, index % rows * step + 1);
                HeatmapRootCanvas.Children.Add(cell);
                _heatmapCells[index] = cell;
            }
        }
    }
}

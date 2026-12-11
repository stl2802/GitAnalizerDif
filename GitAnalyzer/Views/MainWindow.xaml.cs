using Avalonia;
using Avalonia.Input;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Controls;
using Avalonia.Interactivity;
using GitAnalyzer.Models;
using GitAnalyzer.Services;
using GitAnalyzer.ViewModels;

namespace GitAnalyzer.Views
{
    public partial class MainWindow : Window
    {
        private readonly MlServiceProcess _mlService = new();
        private readonly CancellationTokenSource _windowClosed = new();

        public MainWindow()
        {
            InitializeComponent();
            Opened += OnWindowOpened;
            Closed += OnWindowClosed;
        }

        private async void OnWindowOpened(object? sender, EventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;
            await _mlService.MonitorAsync(vm.MlClient,
                status => vm.Dashboard.MlStatus = status, _windowClosed.Token);
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            _windowClosed.Cancel();
            _mlService.Dispose();
            _windowClosed.Dispose();
        }

        private async void OnOpenRepoClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading) return;
            var dialog = new OpenFolderDialog
            {
                Title = "Выберите Git-репозиторий"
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
            await vm.RefreshAsync();
            LoadSelectedTab(vm);
        }

        private async void OnBranchChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading) return;
            if (e.AddedItems.Count == 0 || e.AddedItems[0] is not GitBranch branch || branch == vm.SelectedBranch)
                return;

            await vm.LoadBranchAsync(branch);
            LoadSelectedTab(vm);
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
            switch (tab?.Name)
            {
                case nameof(CommitsTab): vm.Commits.LoadData(); break;
                case nameof(AuthorsTab): vm.Authors.LoadData(); break;
                case nameof(HotspotsTab): vm.Hotspots.LoadData(20); break;
                case nameof(HeatmapTab):
                    UpdateHeatmapAuthors(vm);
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
        private List<CommitInfo>? _heatmapCommits;
        private bool _updatingHeatmapAuthors;
        private DateTime? _selectedHeatmapDate;
        private Border? _selectedHeatmapCell;

        private void UpdateHeatmapAuthors(MainViewModel vm)
        {
            var commits = vm.GetOrLoadCommits();
            if (ReferenceEquals(commits, _heatmapCommits)) return;
            _heatmapCommits = commits;

            var previous = (HeatmapAuthorPicker.SelectedItem as ComboBoxItem)?.Tag as string;
            var options = commits.Select(commit => commit.Author)
                .Where(author => !string.IsNullOrWhiteSpace(author)).Distinct().OrderBy(author => author)
                .Select(author => new ComboBoxItem { Content = author, Tag = author }).ToList();
            options.Insert(0, new ComboBoxItem { Content = "Все авторы" });

            _updatingHeatmapAuthors = true;
            try
            {
                HeatmapAuthorPicker.ItemsSource = options;
                HeatmapAuthorPicker.SelectedItem = options.Find(option => Equals(option.Tag, previous)) ?? options[0];
            }
            finally
            {
                _updatingHeatmapAuthors = false;
            }
        }

        private void OnHeatmapAuthorChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (!_updatingHeatmapAuthors && DataContext is MainViewModel vm && !vm.IsLoading)
                RenderHeatmap(vm);
        }

        private void RenderHeatmap(MainViewModel vm)
        {
            if (_heatmapCells.Length == 0)
                CreateHeatmapCells();

            if ((HeatmapAuthorPicker.SelectedItem as ComboBoxItem)?.Tag is string author)
                vm.Heatmap.LoadDataForAuthor(author);
            else
                vm.Heatmap.LoadData();

            var outsidePeriod = Avalonia.Media.Brush.Parse("#0D1117");
            _selectedHeatmapCell = null;
            foreach (var cell in _heatmapCells)
            {
                cell.Tag = null;
                cell.Background = outsidePeriod;
                cell.BorderThickness = new Thickness(0);
                ToolTip.SetTip(cell, null);
            }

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
                cell.Tag = item.Date;
                ToolTip.SetTip(cell, item.Tooltip);
                if (item.Date == _selectedHeatmapDate)
                    _selectedHeatmapCell = cell;
            }

            HeatmapMonthCanvas.Children.Clear();
            foreach (var month in vm.Heatmap.MonthLabels)
            {
                var label = new TextBlock { Text = month.Label, FontSize = 10 };
                Canvas.SetLeft(label, month.Column * HeatmapViewModel.CellStep + 1);
                HeatmapMonthCanvas.Children.Add(label);
            }
            if (_selectedHeatmapCell == null)
                _selectedHeatmapDate = null;
            UpdateHeatmapDay(vm);
        }

        private void OnHeatmapDayPressed(object? sender, PointerPressedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading ||
                sender is not Border { Tag: DateTime date } cell ||
                !e.GetCurrentPoint(cell).Properties.IsLeftButtonPressed)
                return;

            if (_selectedHeatmapCell != null)
                _selectedHeatmapCell.BorderThickness = new Thickness(0);
            _selectedHeatmapCell = cell;
            _selectedHeatmapDate = date;
            UpdateHeatmapDay(vm);
        }

        private void UpdateHeatmapDay(MainViewModel vm)
        {
            if (_selectedHeatmapDate is not DateTime date || _selectedHeatmapCell == null)
            {
                HeatmapDaySummary.Text = "Выберите день, чтобы посмотреть коммиты.";
                HeatmapDayCommits.ItemsSource = null;
                HeatmapDayCommits.IsVisible = false;
                return;
            }

            _selectedHeatmapCell.BorderBrush = Avalonia.Media.Brushes.White;
            _selectedHeatmapCell.BorderThickness = new Thickness(1);
            var commits = vm.Heatmap.GetCommitsForDay(date);
            HeatmapDaySummary.Text = commits.Count == 0
                ? $"{date:dd.MM.yyyy} · коммитов нет"
                : $"{date:dd.MM.yyyy} · коммитов: {commits.Count}";
            HeatmapDayCommits.ItemsSource = commits;
            HeatmapDayCommits.IsVisible = commits.Count > 0;
        }

        private void OnHeatmapCommitSelected(object? sender, SelectionChangedEventArgs e)
        {
            OpenHeatmapCommitLink.IsVisible = HeatmapDayCommits.SelectedItem is CommitInfo;
        }

        private void OnOpenHeatmapCommitClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm || vm.IsLoading ||
                HeatmapDayCommits.SelectedItem is not CommitInfo selected)
                return;

            vm.Commits.LoadData();
            var commit = vm.Commits.Commits.FirstOrDefault(item => item.Sha == selected.Sha);
            if (commit == null) return;

            MainTabs.SelectedItem = CommitsTab;
            CommitsList.SelectedItem = commit;
        }

        private void CreateHeatmapCells()
        {
            const int rows = HeatmapViewModel.DaysPerWeek;
            const int columns = HeatmapViewModel.WeekCount;
            const int step = HeatmapViewModel.CellStep;
            HeatmapRootCanvas.Width = columns * step + 24;
            HeatmapRootCanvas.Height = rows * step;
            HeatmapMonthCanvas.Width = HeatmapRootCanvas.Width;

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
                cell.PointerPressed += OnHeatmapDayPressed;
                HeatmapRootCanvas.Children.Add(cell);
                _heatmapCells[index] = cell;
            }
        }
    }
}

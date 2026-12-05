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
                    case "Heatmap":
                    vm.Heatmap.LoadData();
                    RenderHeatmap(vm);
                    break;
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
                case "Heatmap":
                    vm.Heatmap.LoadData();
                    RenderHeatmap(vm);
                    break;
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

        private void RenderHeatmap(MainViewModel vm)
        {
            HeatmapCanvas.Children.Clear();
            HeatmapMonthCanvas.Children.Clear();
            HeatmapDayLabelsPanel.Children.Clear();

            var commits = vm.GetOrLoadCommits();
            var dayCount = vm.AnalyticsService.CountCommitsByDay(commits);

            var parsed = new Dictionary<DateTime, int>();
            if (dayCount != null)
            {
                foreach (var kv in dayCount)
                {
                    var parts = kv.Key.Split('-');
                    if (parts.Length == 3 &&
                        int.TryParse(parts[0], out var y) &&
                        int.TryParse(parts[1], out var m) &&
                        int.TryParse(parts[2], out var d))
                    {
                        parsed[new DateTime(y, m, d)] = kv.Value;
                    }
                }
            }

            var today = DateTime.Today;
            var oneYearAgo = today.AddYears(-1);
            var start = oneYearAgo;
            while (start.DayOfWeek != DayOfWeek.Monday)
                start = start.AddDays(-1);

            int totalWeeks = (int)Math.Ceiling((today - start).TotalDays / 7.0);
            const double step = 14;

            HeatmapCanvas.Width = totalWeeks * step + 4;
            HeatmapCanvas.Height = 7 * step;
            HeatmapMonthCanvas.Width = totalWeeks * step + 4;

            // Подписи дней: Пн, Ср, Пт
            string[] dayNames = { "Пн", null, "Ср", null, "Пт", null, null };
            for (int i = 0; i < 7; i++)
            {
                if (dayNames[i] != null)
                    HeatmapDayLabelsPanel.Children.Add(new TextBlock { Text = dayNames[i], FontSize = 10, Width = 14, Height = 14 });
                else
                    HeatmapDayLabelsPanel.Children.Add(new TextBlock { Width = 14, Height = 14 });
            }

            // Подписи месяцев
            var addedMonths = new HashSet<string>();
            for (int w = 0; w < totalWeeks; w++)
            {
                var ws = start.AddDays(w * 7);
                for (int d = 0; d < 7; d++)
                {
                    var dt = ws.AddDays(d);
                    if (dt > today) break;
                    string key = $"{dt.Year}-{dt.Month}";
                    if (!addedMonths.Contains(key))
                    {
                        addedMonths.Add(key);
                        var mtb = new TextBlock { Text = dt.ToString("MMM"), FontSize = 10 };
                        Canvas.SetLeft(mtb, w * step);
                        HeatmapMonthCanvas.Children.Add(mtb);
                        break;
                    }
                }
            }

            // Квадраты
            for (int w = 0; w < totalWeeks; w++)
            {
                var ws = start.AddDays(w * 7);
                for (int dow = 0; dow < 7; dow++)
                {
                    var dt = ws.AddDays(dow);
                    if (dt > today) continue;

                    int count = parsed.TryGetValue(dt, out int v) ? v : 0;
                    string color = count switch
                    {
                        > 10 => "#39d353",
                        > 5  => "#26a641",
                        > 2  => "#006d32",
                        > 0  => "#0e4429",
                        _    => "#161B22"
                    };

                    var border = new Border
                    {
                        Width = 12,
                        Height = 12,
                        Background = Avalonia.Media.Brush.Parse(color)
                    };
                    ToolTip.SetTip(border, $"{dt:dd.MM.yyyy}: {count} commits");
                    Canvas.SetLeft(border, w * step);
                    Canvas.SetTop(border, dow * step);
                    HeatmapCanvas.Children.Add(border);
                }
            }
        }
    }
}
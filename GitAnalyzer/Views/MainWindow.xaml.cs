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
                    vm.IsLoading = true;
                    await System.Threading.Tasks.Task.Run(() => vm.OpenRepository(result));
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
            HeatmapRootCanvas.Children.Clear();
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
            const double monthRow = 16; // Y отступ для клеток (ниже подписей месяцев)

            HeatmapRootCanvas.Width = totalWeeks * step;
            HeatmapRootCanvas.Height = monthRow + 7 * step;

            // Подписи дней: Пн..Вс (слева, выровнены по строкам клеток)
            string[] dayNames = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
            for (int i = 0; i < 7; i++)
                HeatmapDayLabelsPanel.Children.Add(new TextBlock { Text = dayNames[i], FontSize = 10, Width = 16, Height = 14 });

            // Подписи месяцев (Y=0, над клетками)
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
                        Canvas.SetTop(mtb, 0);
                        HeatmapRootCanvas.Children.Add(mtb);
                        break;
                    }
                }
            }

            // Квадраты (Y = monthRow + день_недели * step)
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
                    Canvas.SetTop(border, monthRow + dow * step);
                    HeatmapRootCanvas.Children.Add(border);
                }
            }
        }
    }
}
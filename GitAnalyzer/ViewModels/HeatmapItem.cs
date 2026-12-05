using System.Collections.ObjectModel;

namespace GitAnalyzer.ViewModels
{
    public class HeatmapItem
    {
        public string Color { get; set; } = "#1e1e2e";
        public string Tooltip { get; set; } = "";
    }

    public class HeatmapDayLabel
    {
        public string Label { get; set; } = "";
    }

    public class HeatmapMonthLabel
    {
        public string Label { get; set; } = "";
    }

    public class HeatmapRow
    {
        public string DayName { get; set; } = "";
        public ObservableCollection<HeatmapItem> Cells { get; } = new();
    }
}
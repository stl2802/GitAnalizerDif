using System.Collections.ObjectModel;

namespace GitAnalyzer.ViewModels
{
    public class HeatmapItem
    {
        public string Color { get; set; } = "#161B22";
        public string Tooltip { get; set; } = "";
        public double X { get; set; }
        public double Y { get; set; }
    }

    public class HeatmapDayLabel
    {
        public string Label { get; set; } = "";
        public double Y { get; set; }
    }

    public class HeatmapMonthLabel
    {
        public string Label { get; set; } = "";
        public double X { get; set; }
    }
}
namespace GitAnalyzer.ViewModels
{
    public record HeatmapItem(DateTime Date, int CellIndex, int Count, string Color)
    {
        public string Tooltip => $"{Date:dd.MM.yyyy} · коммитов: {Count}";
    }

    public record HeatmapMonthLabel(string Label, int Column);
}

using System;

namespace GitAnalyzer.Models
{
    /// <summary>
    /// Агрегированная статистика по одному автору.
    /// </summary>
    public class AuthorStats
    {
        public string Name { get; set; }
        public int CommitCount { get; set; }
        public int AddedLines { get; set; }
        public int DeletedLines { get; set; }
        public int FilesChanged { get; set; }
        public DateTime FirstCommitDate { get; set; }
        public DateTime LastCommitDate { get; set; }

        public AuthorStats() { }

        public AuthorStats(string name)
        {
            Name = name;
            CommitCount = 0;
            AddedLines = 0;
            DeletedLines = 0;
            FilesChanged = 0;
        }

        public int TotalLines() => AddedLines + DeletedLines;

        public double AvgLinesPerCommit() =>
            CommitCount > 0 ? (double)TotalLines() / CommitCount : 0.0;
    }
}
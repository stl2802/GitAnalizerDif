using System;
using System.Collections.Generic;
using GitAnalyzer.Models;

namespace GitAnalyzer.Services
{
    public class AnalyticsService
    {
        public Dictionary<string, int> CountCommitsByDay(List<CommitInfo> commits)
        {
            var dayCount = new Dictionary<string, int>();
            foreach (var c in commits)
            {
                string key = $"{c.Date.Year}-{c.Date.Month}-{c.Date.Day}";
                if (!dayCount.ContainsKey(key))
                    dayCount[key] = 0;
                dayCount[key]++;
            }
            return dayCount;
        }

        public Dictionary<string, int> CountCommitsByDayForAuthor(List<CommitInfo> commits, string author)
        {
            var dayCount = new Dictionary<string, int>();
            foreach (var c in commits)
            {
                if (c.Author != author) continue;
                string key = $"{c.Date.Year}-{c.Date.Month}-{c.Date.Day}";
                if (!dayCount.ContainsKey(key))
                    dayCount[key] = 0;
                dayCount[key]++;
            }
            return dayCount;
        }

        public List<AuthorStats> GetAuthorStats(List<CommitInfo> commits)
        {
            var statsMap = new Dictionary<string, AuthorStats>();
            foreach (var c in commits)
            {
                if (!statsMap.ContainsKey(c.Author))
                    statsMap[c.Author] = new AuthorStats(c.Author);

                var s = statsMap[c.Author];
                s.CommitCount++;
                s.AddedLines += c.AddedLines;
                s.DeletedLines += c.DeletedLines;
                s.FilesChanged += c.FilesChanged;

                if (s.FirstCommitDate == default || c.Date < s.FirstCommitDate)
                    s.FirstCommitDate = c.Date;
                if (s.LastCommitDate == default || c.Date > s.LastCommitDate)
                    s.LastCommitDate = c.Date;
            }

            var result = new List<AuthorStats>();
            foreach (var entry in statsMap)
                result.Add(entry.Value);
            return result;
        }

        public List<FileHotspot> GetTopHotspots(List<CommitInfo> commits, int topN)
        {
            var hotspotMap = new Dictionary<string, FileHotspot>(StringComparer.Ordinal);
            foreach (var commit in commits)
            {
                foreach (var file in commit.FileChanges)
                {
                    if (!hotspotMap.TryGetValue(file.Path, out var hotspot))
                    {
                        hotspot = new FileHotspot(file.Path);
                        hotspotMap.Add(file.Path, hotspot);
                    }

                    hotspot.ChangeCount++;
                    hotspot.AddedLines += file.AddedLines;
                    hotspot.DeletedLines += file.DeletedLines;
                    if (!hotspot.Authors.Contains(commit.Author))
                        hotspot.Authors.Add(commit.Author);
                }
            }

            return hotspotMap.Values.OrderByDescending(file => file.ChangeCount)
                .ThenBy(file => file.FilePath, StringComparer.Ordinal)
                .Take(topN).ToList();
        }

        public int[,] GetHourlyActivity(List<CommitInfo> commits)
        {
            int[,] activity = new int[7, 24];
            foreach (var c in commits)
            {
                int dayOfWeek = (int)c.Date.DayOfWeek;
                int hour = c.Date.Hour;
                activity[dayOfWeek, hour]++;
            }
            return activity;
        }

        public Dictionary<DateTime, int> GetCodeGrowth(List<CommitInfo> commits)
        {
            var sorted = new List<CommitInfo>(commits);
            sorted.Sort((a, b) => a.Date.CompareTo(b.Date));

            var growth = new Dictionary<DateTime, int>();
            int total = 0;

            foreach (var c in sorted)
            {
                total += c.AddedLines - c.DeletedLines;
                // Ключ по дате без времени, чтобы группировать по дням
                var dayKey = c.Date.Date;
                growth[dayKey] = total;
            }
            return growth;
        }

        public List<CommitInfo> FilterByDate(List<CommitInfo> commits, DateTime from, DateTime to)
        {
            var filtered = new List<CommitInfo>();
            foreach (var c in commits)
                if (c.Date >= from && c.Date <= to)
                    filtered.Add(c);
            return filtered;
        }

        public List<CommitInfo> FilterByAuthor(List<CommitInfo> commits, string author)
        {
            var filtered = new List<CommitInfo>();
            foreach (var c in commits)
                if (c.Author == author)
                    filtered.Add(c);
            return filtered;
        }
    }
}

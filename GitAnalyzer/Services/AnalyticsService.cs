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
            var hotspotMap = new Dictionary<string, FileHotspot>();
            foreach (var c in commits) { }

            var result = new List<FileHotspot>();
            foreach (var entry in hotspotMap)
                result.Add(entry.Value);

            for (int i = 0; i < result.Count - 1; i++)
                for (int j = i + 1; j < result.Count; j++)
                    if (result[j].ChangeCount > result[i].ChangeCount)
                    {
                        var t = result[i]; result[i] = result[j]; result[j] = t;
                    }

            while (result.Count > topN)
                result.RemoveAt(result.Count - 1);

            return result;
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
            var growth = new Dictionary<DateTime, int>();
            int total = 0;

            for (int i = 0; i < commits.Count - 1; i++)
                for (int j = i + 1; j < commits.Count; j++)
                    if (commits[j].Date < commits[i].Date)
                    {
                        var t = commits[i]; commits[i] = commits[j]; commits[j] = t;
                    }

            foreach (var c in commits)
            {
                total += c.AddedLines - c.DeletedLines;
                growth[c.Date] = total;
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
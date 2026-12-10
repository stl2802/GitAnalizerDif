using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using GitAnalyzer.Models;

namespace GitAnalyzer.Services
{
    public class MlClient
    {
        private readonly HttpClient _http;
        private readonly string _baseUrl;

        public MlClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        }

        public bool IsAvailable() => IsAvailableAsync().GetAwaiter().GetResult();

        public async Task<bool> IsAvailableAsync()
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                using var response = await _http.GetAsync(_baseUrl + "/health", timeout.Token)
                    .ConfigureAwait(false);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public BurnoutReport AnalyzeBurnout(List<CommitInfo> commits, string author)
        {
            var report = new BurnoutReport(author);
            try
            {
                var authorCommits = new List<CommitInfo>();
                foreach (var c in commits)
                    if (c.Author == author) authorCommits.Add(c);

                string json = SerializeCommits(authorCommits);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = _http.PostAsync(_baseUrl + "/burnout", content)
                    .ConfigureAwait(false).GetAwaiter().GetResult();

                if (response.IsSuccessStatusCode)
                {
                    var body = response.Content.ReadAsStringAsync()
                        .ConfigureAwait(false).GetAwaiter().GetResult();
                    var result = JsonSerializer.Deserialize<BurnoutResponse>(body);
                    if (result != null)
                    {
                        report.WeeklyStressLevels = result.weekly_stress ?? new List<double>();
                        report.WeekLabels = result.week_labels ?? new List<string>();
                        report.Summary = result.summary ?? "";
                        report.OverallScore = result.overall_score;
                    }
                }
                Console.WriteLine($"Burnout для {author} — {authorCommits.Count} коммитов");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка ML (/burnout): " + ex.Message);
            }
            return report;
        }

        public CodeStory GenerateCodeStory(List<CommitInfo> commits)
        {
            var story = new CodeStory();
            try
            {
                string json = SerializeCommits(commits);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = _http.PostAsync(_baseUrl + "/codestory", content)
                    .ConfigureAwait(false).GetAwaiter().GetResult();

                if (response.IsSuccessStatusCode)
                {
                    var body = response.Content.ReadAsStringAsync()
                        .ConfigureAwait(false).GetAwaiter().GetResult();
                    var result = JsonSerializer.Deserialize<CodeStoryResponse>(body);
                    if (result != null)
                    {
                        story.Title = result.title ?? "";
                        story.Chapters = result.chapters ?? new List<string>();
                        story.FullText = result.full_text ?? "";
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка ML (/codestory): " + ex.Message);
            }
            return story;
        }

        private string SerializeCommits(List<CommitInfo> commits)
        {
            var dtos = new List<CommitDto>();
            foreach (var c in commits)
                dtos.Add(new CommitDto
                {
                    sha = c.Sha,
                    author = c.Author,
                    email = c.Email,
                    date = c.Date.ToString("o"),
                    message = c.Message,
                    added_lines = c.AddedLines,
                    deleted_lines = c.DeletedLines,
                    files_changed = c.FilesChanged
                });
            return JsonSerializer.Serialize(new { commits = dtos });
        }

        private class BurnoutResponse
        {
            public string? summary { get; set; }
            public double overall_score { get; set; }
            public List<double>? weekly_stress { get; set; }
            public List<string>? week_labels { get; set; }
        }

        private class CodeStoryResponse
        {
            public string? title { get; set; }
            public List<string>? chapters { get; set; }
            public string? full_text { get; set; }
        }

        private class CommitDto
        {
            public string sha { get; set; }
            public string author { get; set; }
            public string email { get; set; }
            public string date { get; set; }
            public string message { get; set; }
            public int added_lines { get; set; }
            public int deleted_lines { get; set; }
            public int files_changed { get; set; }
        }
    }
}

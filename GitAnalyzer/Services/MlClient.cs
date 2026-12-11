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

        public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(2));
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
            try
            {
                return AnalyzeBurnoutAsync(commits, author).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка ML (/burnout): " + ex.Message);
                return new BurnoutReport(author);
            }
        }

        public async Task<BurnoutReport> AnalyzeBurnoutAsync(List<CommitInfo> commits, string author)
        {
            var authorCommits = commits.Where(c => c.Author == author).ToList();
            if (authorCommits.Count == 0)
                throw new InvalidOperationException("У выбранного автора нет коммитов.");

            var result = await PostCommitsAsync<BurnoutResponse>("/burnout", authorCommits)
                .ConfigureAwait(false);
            return new BurnoutReport(author)
            {
                WeeklyStressLevels = result.weekly_stress ?? new List<double>(),
                WeekLabels = result.week_labels ?? new List<string>(),
                Summary = result.summary ?? "",
                OverallScore = result.overall_score
            };
        }

        public CodeStory GenerateCodeStory(List<CommitInfo> commits)
        {
            try
            {
                return GenerateCodeStoryAsync(commits).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка ML (/codestory): " + ex.Message);
                return new CodeStory();
            }
        }

        public async Task<CodeStory> GenerateCodeStoryAsync(List<CommitInfo> commits, string? projectName = null)
        {
            var result = await PostCommitsAsync<CodeStoryResponse>("/codestory", commits, projectName)
                .ConfigureAwait(false);
            return new CodeStory
            {
                Title = projectName ?? result.title ?? "",
                Chapters = result.chapters ?? new List<string>(),
                FullText = result.full_text ?? ""
            };
        }

        private async Task<T> PostCommitsAsync<T>(string endpoint, List<CommitInfo> commits, string? projectName = null)
            where T : class
        {
            if (commits.Count == 0)
                throw new InvalidOperationException("В репозитории нет коммитов.");

            var json = await Task.Run(() => SerializeCommits(commits, projectName)).ConfigureAwait(false);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _http.PostAsync(_baseUrl + endpoint, content)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(body)
                ?? throw new InvalidOperationException("ML-сервис вернул пустой ответ.");
        }

        private string SerializeCommits(List<CommitInfo> commits, string? projectName)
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
            return projectName == null
                ? JsonSerializer.Serialize(new { commits = dtos })
                : JsonSerializer.Serialize(new { commits = dtos, project_name = projectName });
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

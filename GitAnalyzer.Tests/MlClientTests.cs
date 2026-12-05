using System.Net;
using System.Text.Json;
using GitAnalyzer.Models;
using GitAnalyzer.Services;
using Moq;
using Moq.Protected;

namespace GitAnalyzer.Tests;

public class MlClientTests
{
    private static List<CommitInfo> SampleCommits => new()
    {
        new CommitInfo
        {
            Sha = "abc123", Author = "alice", Email = "a@b.com",
            Date = new DateTime(2024, 1, 1, 10, 0, 0),
            Message = "fix", AddedLines = 5, DeletedLines = 1, FilesChanged = 2
        }
    };

    private static Mock<HttpMessageHandler> CreateMockHandler(
        HttpStatusCode statusCode, object? responseBody = null)
    {
        var mock = new Mock<HttpMessageHandler>();

        mock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() =>
            {
                var content = responseBody != null
                    ? JsonSerializer.Serialize(responseBody)
                    : "{}";
                return new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(content)
                };
            });

        return mock;
    }

    [Fact]
    public void IsAvailable_ReturnsTrue_OnHealthOk()
    {
        var mock = CreateMockHandler(HttpStatusCode.OK);
        var client = new MlClient("http://localhost:8765");
        // Используем рефлексию чтобы подменить HttpClient
        SetHttpClient(client, mock.Object);

        var result = client.IsAvailable();
        Assert.True(result);
    }

    [Fact]
    public void IsAvailable_ReturnsFalse_OnHealthFail()
    {
        var mock = CreateMockHandler(HttpStatusCode.ServiceUnavailable);
        var client = new MlClient("http://localhost:8765");
        SetHttpClient(client, mock.Object);

        var result = client.IsAvailable();
        Assert.False(result);
    }

    [Fact]
    public void IsAvailable_ReturnsFalse_OnException()
    {
        var mock = new Mock<HttpMessageHandler>();
        mock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("timeout"));

        var client = new MlClient("http://localhost:8765");
        SetHttpClient(client, mock.Object);

        var result = client.IsAvailable();
        Assert.False(result);
    }

    [Fact]
    public void AnalyzeBurnout_ReturnsReport_OnSuccess()
    {
        var burnoutResponse = new
        {
            summary = "Средний уровень стресса",
            overall_score = 0.65,
            weekly_stress = new[] { 0.3, 0.6, 0.8 },
            week_labels = new[] { "W1", "W2", "W3" }
        };

        var mock = CreateMockHandler(HttpStatusCode.OK, burnoutResponse);
        var client = new MlClient("http://localhost:8765");
        SetHttpClient(client, mock.Object);

        var report = client.AnalyzeBurnout(SampleCommits, "alice");

        Assert.Equal("alice", report.Author);
        Assert.Equal(0.65, report.OverallScore);
        Assert.Equal(3, report.WeeklyStressLevels.Count);
        Assert.Equal(3, report.WeekLabels.Count);
        Assert.Equal("Средний уровень стресса", report.Summary);
    }

    [Fact]
    public void AnalyzeBurnout_ReturnsEmptyReport_OnError()
    {
        var mock = CreateMockHandler(HttpStatusCode.InternalServerError);
        var client = new MlClient("http://localhost:8765");
        SetHttpClient(client, mock.Object);

        var report = client.AnalyzeBurnout(SampleCommits, "alice");

        Assert.Equal("alice", report.Author);
        Assert.Empty(report.WeeklyStressLevels);
        Assert.Empty(report.WeekLabels);
    }

    [Fact]
    public void GenerateCodeStory_ReturnsStory_OnSuccess()
    {
        var storyResponse = new
        {
            title = "Project History",
            chapters = new[] { "Chapter 1", "Chapter 2" },
            full_text = "Полный текст истории"
        };

        var mock = CreateMockHandler(HttpStatusCode.OK, storyResponse);
        var client = new MlClient("http://localhost:8765");
        SetHttpClient(client, mock.Object);

        var story = client.GenerateCodeStory(SampleCommits);

        Assert.Equal("Project History", story.Title);
        Assert.Equal(2, story.Chapters.Count);
        Assert.Equal("Полный текст истории", story.FullText);
    }

    [Fact]
    public void GenerateCodeStory_ReturnsEmpty_OnError()
    {
        var mock = CreateMockHandler(HttpStatusCode.BadRequest);
        var client = new MlClient("http://localhost:8765");
        SetHttpClient(client, mock.Object);

        var story = client.GenerateCodeStory(SampleCommits);

        Assert.Null(story.Title);
        Assert.Empty(story.Chapters);
    }

    /// <summary>
    /// Подменяем внутренний HttpClient через рефлексию для тестов.
    /// </summary>
    private static void SetHttpClient(MlClient client, HttpMessageHandler handler)
    {
        var httpField = typeof(MlClient).GetField("_http",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (httpField != null)
        {
            httpField.SetValue(client, new HttpClient(handler));
        }
    }
}
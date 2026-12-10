using CommunityToolkit.Mvvm.ComponentModel;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public partial class BurnoutViewModel : ObservableObject
    {
        private readonly MainViewModel _main;

        [ObservableProperty] private string[] _authors = Array.Empty<string>();
        [ObservableProperty] private string? _selectedAuthor;
        [ObservableProperty] private BurnoutReport? _report;
        [ObservableProperty] private string _status = "";
        [ObservableProperty] private bool _isBusy;

        public BurnoutViewModel(MainViewModel main) { _main = main; }

        public void UpdateAuthors(List<CommitInfo> commits)
        {
            var previousAuthor = SelectedAuthor;
            Authors = commits.Select(commit => commit.Author)
                .Where(author => !string.IsNullOrWhiteSpace(author))
                .Distinct().OrderBy(author => author).ToArray();
            SelectedAuthor = previousAuthor != null && Authors.Contains(previousAuthor)
                ? previousAuthor
                : Authors.FirstOrDefault();
            Report = null;
            Status = "";
        }

        partial void OnSelectedAuthorChanged(string? value)
        {
            Report = null;
            Status = "";
        }

        public async Task AnalyzeAsync()
        {
            if (IsBusy) return;
            var author = SelectedAuthor;
            if (string.IsNullOrWhiteSpace(author))
            {
                Status = "Откройте репозиторий с коммитами и выберите автора.";
                return;
            }

            var commits = _main.GetOrLoadCommits();
            IsBusy = true;
            Report = null;
            Status = "Анализируем коммиты…";
            try
            {
                var report = await _main.MlClient.AnalyzeBurnoutAsync(commits, author);
                if (ReferenceEquals(commits, _main.CachedCommits) && SelectedAuthor == author)
                {
                    Report = report;
                    Status = "";
                }
            }
            catch (Exception ex)
            {
                if (ReferenceEquals(commits, _main.CachedCommits) && SelectedAuthor == author)
                    Status = "Ошибка анализа. " + ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}

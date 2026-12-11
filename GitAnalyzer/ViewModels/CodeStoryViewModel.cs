using CommunityToolkit.Mvvm.ComponentModel;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    public partial class CodeStoryViewModel : ObservableObject
    {
        private readonly MainViewModel _main;

        [ObservableProperty] private CodeStory? _story;
        [ObservableProperty] private string _status = "";
        [ObservableProperty] private bool _isBusy;

        public CodeStoryViewModel(MainViewModel main) { _main = main; }

        public void Clear()
        {
            Story = null;
            Status = "";
        }

        public async Task GenerateAsync()
        {
            if (IsBusy) return;
            var commits = _main.GetOrLoadCommits();
            string? projectName = null;
            if (_main.CurrentRepoPath.Length > 0)
            {
                var folder = new DirectoryInfo(_main.CurrentRepoPath);
                projectName = folder.Name == ".git" ? folder.Parent?.Name : folder.Name;
            }
            IsBusy = true;
            Story = null;
            Status = "Генерируем историю…";
            try
            {
                var story = await _main.MlClient.GenerateCodeStoryAsync(commits, projectName);
                if (ReferenceEquals(commits, _main.CachedCommits))
                {
                    Story = story;
                    Status = "";
                }
            }
            catch (Exception ex)
            {
                if (ReferenceEquals(commits, _main.CachedCommits))
                    Status = "Ошибка генерации. " + ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}

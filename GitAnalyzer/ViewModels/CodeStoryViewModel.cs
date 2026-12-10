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
            IsBusy = true;
            Story = null;
            Status = "Генерируем историю…";
            try
            {
                var story = await _main.MlClient.GenerateCodeStoryAsync(commits);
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

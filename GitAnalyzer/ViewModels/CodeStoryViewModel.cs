using System;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Code Story" — нарратив истории проекта.
    /// </summary>
    public class CodeStoryViewModel
    {
        private MainViewModel _main;
        public CodeStory Story { get; private set; }

        public CodeStoryViewModel(MainViewModel main) { _main = main; }

        /// <summary>
        /// Запросить генерацию истории проекта.
        /// </summary>
        public void Generate()
        {
            var commits = _main.GitService.GetCommits();
            Story = _main.MlClient.GenerateCodeStory(commits);
        }
    }
}
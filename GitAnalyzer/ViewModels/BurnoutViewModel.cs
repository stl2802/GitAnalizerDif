using System;
using System.Collections.Generic;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Burnout Detector" — анализ выгорания разработчика.
    /// </summary>
    public class BurnoutViewModel
    {
        private MainViewModel _main;
        public BurnoutReport Report { get; private set; }

        public BurnoutViewModel(MainViewModel main) { _main = main; }

        /// <summary>
        /// Запросить ML-анализ для автора.
        /// </summary>
        public void Analyze(string author)
        {
            var commits = _main.GitService.GetCommits();
            Report = _main.MlClient.AnalyzeBurnout(commits, author);
        }
    }
}
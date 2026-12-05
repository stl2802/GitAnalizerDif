using System;
using System.Collections.Generic;
using GitAnalyzer.Models;

namespace GitAnalyzer.ViewModels
{
    /// <summary>
    /// Экран "Горячие файлы" — топ изменяемых файлов.
    /// </summary>
    public class HotspotsViewModel
    {
        private MainViewModel _main;
        public List<FileHotspot> Hotspots { get; private set; }

        public HotspotsViewModel(MainViewModel main) { _main = main; }

        public void LoadData(int topN)
        {
            var commits = _main.GitService.GetCommits();
            Hotspots = _main.AnalyticsService.GetTopHotspots(commits, topN);
        }
    }
}
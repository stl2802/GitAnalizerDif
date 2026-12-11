using System;
using System.Collections.Generic;

namespace GitAnalyzer.Models
{
    /// <summary>
    /// Сгенерированная текстовая история развития проекта.
    /// </summary>
    public class CodeStory
    {
        public string Title { get; set; }
        public List<string> Chapters { get; set; }
        public string FullText { get; set; }
        public bool HasChapters => Chapters.Count > 0;

        public CodeStory()
        {
            Chapters = new List<string>();
        }

        public CodeStory(string title)
        {
            Title = title;
            Chapters = new List<string>();
        }
    }
}

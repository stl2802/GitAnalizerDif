using System;
using System.Collections.Generic;

namespace GitAnalyzer.Models
{
    /// <summary>
    /// Информация о файле, который часто менялся (горячая точка).
    /// </summary>
    public class FileHotspot
    {
        public string FilePath { get; set; }
        public int ChangeCount { get; set; }
        public int AddedLines { get; set; }
        public int DeletedLines { get; set; }
        public List<string> Authors { get; set; }

        public FileHotspot()
        {
            Authors = new List<string>();
        }

        public FileHotspot(string filePath)
        {
            FilePath = filePath;
            ChangeCount = 0;
            AddedLines = 0;
            DeletedLines = 0;
            Authors = new List<string>();
        }

        public int TotalChanges() => AddedLines + DeletedLines;

        public string FileName()
        {
            int lastSlash = FilePath.LastIndexOf('/');
            int lastBackslash = FilePath.LastIndexOf('\\');
            int separator = Math.Max(lastSlash, lastBackslash);
            return separator >= 0 ? FilePath.Substring(separator + 1) : FilePath;
        }
    }
}
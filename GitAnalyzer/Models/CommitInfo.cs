using System;

namespace GitAnalyzer.Models
{
    /// <summary>
    /// Данные об одном коммите: хеш, автор, дата, сообщение, статистика изменений.
    /// </summary>
    public class CommitInfo
    {
        public string Sha { get; set; }
        public string Author { get; set; }
        public string Email { get; set; }
        public DateTime Date { get; set; }
        public string Message { get; set; }
        public int AddedLines { get; set; }
        public int DeletedLines { get; set; }
        public int FilesChanged { get; set; }
        public IReadOnlyList<CommitFileChange> FileChanges { get; set; } = Array.Empty<CommitFileChange>();
        public string Branch { get; set; }

        public CommitInfo() { }

        public CommitInfo(string sha, string author, string email, DateTime date,
                          string message, int addedLines, int deletedLines,
                          int filesChanged, string branch)
        {
            Sha = sha;
            Author = author;
            Email = email;
            Date = date;
            Message = message;
            AddedLines = addedLines;
            DeletedLines = deletedLines;
            FilesChanged = filesChanged;
            Branch = branch;
        }

        public int TotalLines => AddedLines + DeletedLines;

        public override string ToString()
        {
            return $"{Sha.Substring(0, 7)} {Author} {Date.ToShortDateString()} {Message}";
        }
    }

    public record CommitFileChange(string Path, int AddedLines, int DeletedLines);
}

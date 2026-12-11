using System;
using System.Collections.Generic;
using System.Linq;
using GitAnalyzer.Models;
using LibGit2Sharp;

namespace GitAnalyzer.Services
{
    public class GitService
    {
        private Repository? _repo;
        private Dictionary<(string Commit, string? Parent), (int Added, int Deleted, IReadOnlyList<CommitFileChange> Files)> _diffStats = new();

        public bool OpenRepository(string path)
        {
            try
            {
                var repo = new Repository(path);
                Close();
                _repo = repo;
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка открытия репозитория: " + ex.Message);
                return false;
            }
        }

        public List<CommitInfo> GetCommits()
        {
            var commits = new List<CommitInfo>();
            try
            {
                if (_repo == null) return commits;
                foreach (var c in _repo.Head.Commits)
                {
                    commits.Add(new CommitInfo
                    {
                        Sha = c.Sha,
                        Author = c.Author.Name,
                        Email = c.Author.Email,
                        Date = c.Author.When.DateTime,
                        Message = c.MessageShort,
                        Branch = _repo.Head.FriendlyName
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка чтения коммитов: " + ex.Message);
            }
            return commits;
        }

        public List<CommitInfo> GetCommitsWithDiff(string? branchReference = null)
        {
            var commits = new List<CommitInfo>();
            try
            {
                if (_repo == null) return commits;
                var head = _repo.Head;
                var selectedBranch = branchReference == null || branchReference == head.CanonicalName
                    ? head
                    : _repo.Branches[branchReference];
                if (selectedBranch?.Tip == null) return commits;
                var branch = selectedBranch.FriendlyName;
                var stats = new Dictionary<(string Commit, string? Parent), (int Added, int Deleted, IReadOnlyList<CommitFileChange> Files)>();
                foreach (var c in selectedBranch.Commits)
                {
                    var info = new CommitInfo
                    {
                        Sha = c.Sha,
                        Author = c.Author.Name,
                        Email = c.Author.Email,
                        Date = c.Author.When.DateTime,
                        Message = c.MessageShort,
                        Branch = branch
                    };
                    try
                    {
                        var parent = c.Parents.FirstOrDefault();
                        // У shallow-клона первый родитель может появиться после fetch.
                        var key = (info.Sha, parent?.Sha);
                        if (!_diffStats.TryGetValue(key, out var diff))
                        {
                            var parentTree = parent?.Tree;
                            using var patch = _repo.Diff.Compare<Patch>(parentTree, c.Tree);
                            using var changes = _repo.Diff.Compare<TreeChanges>(parentTree, c.Tree);
                            var linesByPath = patch.GroupBy(file => file.Path)
                                .ToDictionary(files => files.Key,
                                    files => (Added: files.Sum(file => file.LinesAdded),
                                              Deleted: files.Sum(file => file.LinesDeleted)),
                                    StringComparer.Ordinal);
                            var files = changes.Select(change => change.Path)
                                .Distinct(StringComparer.Ordinal)
                                .Select(path =>
                                {
                                    linesByPath.TryGetValue(path, out var lines);
                                    return new CommitFileChange(path, lines.Added, lines.Deleted);
                                }).ToArray();
                            diff = (patch.LinesAdded, patch.LinesDeleted, files);
                        }
                        stats[key] = diff;
                        (info.AddedLines, info.DeletedLines, info.FileChanges) = diff;
                        info.FilesChanged = diff.Files.Count;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Ошибка diff для коммита " + info.Sha[..7] + ": " + ex.Message);
                    }
                    commits.Add(info);
                }
                _diffStats = stats;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка чтения коммитов с diff: " + ex.Message);
            }
            return commits;
        }

        public List<GitBranch> GetAnalysisBranches()
        {
            if (_repo == null) return new();
            var head = _repo.Head;
            var current = _repo.Info.IsHeadDetached
                ? new GitBranch("HEAD (без ветки)", null)
                : new GitBranch(head.FriendlyName, head.CanonicalName);

            var branches = _repo.Branches
                .Where(branch => branch.CanonicalName != current.Reference &&
                                 _repo.Refs[branch.CanonicalName] is not SymbolicReference)
                .OrderBy(branch => branch.IsRemote)
                .ThenBy(branch => branch.FriendlyName, StringComparer.Ordinal)
                .Select(branch => new GitBranch(branch.FriendlyName, branch.CanonicalName))
                .ToList();
            branches.Insert(0, current);
            return branches;
        }

        public string GetDiff(string sha)
        {
            try
            {
                if (_repo == null) return "Репозиторий не открыт";
                var commit = _repo.Lookup<Commit>(sha);
                if (commit == null) return "Коммит не найден: " + sha;
                if (commit.Parents.Count() > 0)
                {
                    var parent = commit.Parents.First();
                    var patch = _repo.Diff.Compare<Patch>(parent.Tree, commit.Tree);
                    return patch.Content;
                }
                else
                {
                    var patch = _repo.Diff.Compare<Patch>(null, commit.Tree);
                    return patch.Content;
                }
            }
            catch (Exception ex)
            {
                return "Ошибка получения diff: " + ex.Message;
            }
        }

        public List<string> GetBranches()
        {
            var branches = new List<string>();
            try
            {
                if (_repo == null) return branches;
                foreach (var b in _repo.Branches)
                    if (!b.IsRemote)
                        branches.Add(b.FriendlyName);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка получения веток: " + ex.Message);
            }
            return branches;
        }

        public bool CheckoutBranch(string branchName)
        {
            try
            {
                if (_repo == null) return false;
                var branch = _repo.Branches[branchName];
                if (branch == null) return false;
                Commands.Checkout(_repo, branch);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка переключения ветки: " + ex.Message);
                return false;
            }
        }

        public bool CloneRepository(string url, string localPath)
        {
            try
            {
                var result = Repository.Clone(url, localPath);
                return OpenRepository(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка клонирования: " + ex.Message);
                return false;
            }
        }

        public void Close()
        {
            _repo?.Dispose();
            _repo = null;
            _diffStats.Clear();
        }
    }
}

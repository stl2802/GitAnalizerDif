using System;
using System.Collections.Generic;
using System.Linq;
using GitAnalyzer.Models;
using LibGit2Sharp;

namespace GitAnalyzer.Services
{
    public class GitService
    {
        private Repository _repo;

        public bool OpenRepository(string path)
        {
            try
            {
                _repo = new Repository(path);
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

        public List<CommitInfo> GetCommitsWithDiff()
        {
            var commits = new List<CommitInfo>();
            try
            {
                if (_repo == null) return commits;
                foreach (var c in _repo.Head.Commits)
                {
                    var info = new CommitInfo
                    {
                        Sha = c.Sha,
                        Author = c.Author.Name,
                        Email = c.Author.Email,
                        Date = c.Author.When.DateTime,
                        Message = c.MessageShort,
                        Branch = _repo.Head.FriendlyName
                    };
                    FillCommitDiff(c, info);
                    commits.Add(info);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка чтения коммитов с diff: " + ex.Message);
            }
            return commits;
        }

        private void FillCommitDiff(Commit commit, CommitInfo info)
        {
            try
            {
                if (commit.Parents.Count() > 0)
                {
                    var parent = commit.Parents.First();
                    using var changes = _repo.Diff.Compare<TreeChanges>(parent.Tree, commit.Tree);
                    foreach (var change in changes)
                    {
                        var patch = _repo.Diff.Compare<Patch>(parent.Tree, commit.Tree, new[] { change.Path });
                        info.AddedLines += (int)patch.LinesAdded;
                        info.DeletedLines += (int)patch.LinesDeleted;
                    }
                    info.FilesChanged = changes.Count();
                }
                else
                {
                    using var changes = _repo.Diff.Compare<TreeChanges>(null, commit.Tree);
                    foreach (var change in changes)
                    {
                        var patch = _repo.Diff.Compare<Patch>(null, commit.Tree, new[] { change.Path });
                        info.AddedLines += (int)patch.LinesAdded;
                        info.DeletedLines += (int)patch.LinesDeleted;
                    }
                    info.FilesChanged = changes.Count();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка diff для коммита " + info.Sha[..7] + ": " + ex.Message);
            }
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
                _repo = new Repository(result);
                return true;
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
        }
    }
}
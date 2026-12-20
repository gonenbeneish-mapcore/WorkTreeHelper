using System.IO;
using WorktreeHelper;
using Xunit;

namespace WorktreeHelper.Tests;

public class ParseWorktreeListTests
{
    private const string ThreeWorktrees = """
        worktree D:/git/mapcore
        HEAD 4ed7acfb4a0eccefee3ba1ac1546c8f9d1db0bbb
        branch refs/heads/feature/map-camera-navigator

        worktree D:/git/mapcore2
        HEAD 8d23620368e22ebc2e5a34158f29a168d7028631
        branch refs/heads/bug/arrow-calculations

        worktree D:/git/mapcore3
        HEAD 172fb6c2d5fce2d71fb3a9087d891cf0a0dcdf33
        detached

        """;

    [Fact]
    public void Reads_every_worktree()
    {
        var list = GitService.Parse(ThreeWorktrees);
        Assert.Equal(3, list.Count);
        Assert.Equal(new[] { "mapcore", "mapcore2", "mapcore3" }, list.Select(w => w.Name));
    }

    [Fact]
    public void Strips_the_refs_heads_prefix()
        => Assert.Equal("feature/map-camera-navigator", GitService.Parse(ThreeWorktrees)[0].Branch);

    [Fact]
    public void Marks_only_the_first_worktree_as_main()
        => Assert.Equal(new[] { true, false, false }, GitService.Parse(ThreeWorktrees).Select(w => w.IsMain));

    [Fact]
    public void Turns_forward_slashes_into_windows_separators()
        => Assert.Equal(@"D:\git\mapcore", GitService.Parse(ThreeWorktrees)[0].Path);

    [Fact]
    public void Shows_a_detached_head_as_its_short_hash()
    {
        var detached = GitService.Parse(ThreeWorktrees)[2];
        Assert.True(detached.IsDetached);
        Assert.Equal("detached @ 172fb6c", detached.DisplayBranch);
    }

    [Fact]
    public void Reads_bare_locked_and_prunable_flags()
    {
        var list = GitService.Parse("""
            worktree D:/git/bare
            bare

            worktree D:/git/wt
            HEAD 1111111111111111111111111111111111111111
            branch refs/heads/main
            locked reason goes here
            prunable gitdir file points to non-existent location

            """);

        Assert.True(list[0].IsBare);
        Assert.Equal("(bare)", list[0].DisplayBranch);
        // Being the main worktree is not worth a badge; only these two are.
        Assert.False(list[0].HasBadges);

        Assert.True(list[1].IsLocked);
        Assert.True(list[1].IsPrunable);
        Assert.Equal("locked · prunable", list[1].Badges);
    }

    [Fact]
    public void Handles_crlf_line_endings()
    {
        var list = GitService.Parse("worktree D:/git/a\r\nHEAD 2222222222222222222222222222222222222222\r\nbranch refs/heads/main\r\n\r\n");
        Assert.Single(list);
        Assert.Equal("main", list[0].Branch);
    }

    [Fact]
    public void Records_the_last_worktree_when_the_trailing_blank_line_is_missing()
    {
        var list = GitService.Parse("worktree D:/git/a\nHEAD 3333333333333333333333333333333333333333\nbranch refs/heads/main");
        Assert.Single(list);
    }

    [Fact]
    public void Returns_nothing_for_empty_output() => Assert.Empty(GitService.Parse(""));
}

public class ParseStatusTests
{
    [Fact]
    public void A_clean_worktree_level_with_upstream_has_nothing_to_report()
    {
        var status = GitService.ParseStatus("""
            # branch.oid 1111111111111111111111111111111111111111
            # branch.head main
            # branch.upstream origin/main
            # branch.ab +0 -0

            """);

        Assert.Equal(new WorktreeStatus(0, 0, 0, "origin/main"), status);
    }

    [Fact]
    public void Counts_changed_unmerged_and_untracked_paths()
    {
        var status = GitService.ParseStatus("""
            # branch.head main
            1 .M N... 100644 100644 100644 aaa bbb src/changed.cs
            2 R. N... 100644 100644 100644 ccc ddd R100 new.cs	old.cs
            u UU N... 100644 100644 100644 100644 eee fff ggg conflict.cs
            ? untracked.txt

            """);

        Assert.Equal(4, status.Changes);
        Assert.Equal(0, status.Ahead);
    }

    [Fact]
    public void Reads_the_upstream_name()
        => Assert.Equal("origin/feature", GitService.ParseStatus("# branch.upstream origin/feature\n").Upstream);

    [Fact]
    public void Reads_ahead_and_behind()
    {
        var status = GitService.ParseStatus("# branch.ab +2 -13\n");
        Assert.Equal(2, status.Ahead);
        Assert.Equal(13, status.Behind);
    }

    [Fact]
    public void A_branch_with_no_upstream_reports_no_drift()
    {
        // git omits branch.ab entirely rather than printing zeroes.
        var status = GitService.ParseStatus("# branch.head local-only\n# branch.upstream\n");
        Assert.Equal(0, status.Ahead);
        Assert.Equal(0, status.Behind);
        Assert.Equal(0, status.Changes);
    }

    [Fact]
    public void Header_lines_are_never_counted_as_changes()
        => Assert.Equal(0, GitService.ParseStatus("# branch.oid abc\n# branch.head main\n").Changes);
}

public class MissingFolderTests
{
    [Fact]
    public async Task A_folder_that_has_gone_is_not_reported_as_git_missing()
    {
        var gone = Path.Combine(Path.GetTempPath(), "WorktreeHelper.Tests." + Guid.NewGuid().ToString("N"));
        var ex = await Assert.ThrowsAsync<DirectoryNotFoundException>(() => GitService.ListWorktreesAsync(gone));
        Assert.Contains(gone, ex.Message);
    }
}

public class StatusLeavesNoLockTests
{
    [Fact]
    public async Task Reading_the_status_never_writes_the_index()
    {
        // What git status would otherwise rewrite, taking index.lock to do it: a file whose
        // time changed and whose content did not. A status ended partway through that left
        // the lock behind, and the worktree refusing git until it was deleted by hand.
        var repo = Path.Combine(Path.GetTempPath(), "WorktreeHelper.Tests." + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(repo);
        try
        {
            if (!Git(repo, "init -q") || !Git(repo, "config user.email test@example.invalid") ||
                !Git(repo, "config user.name test")) return; // no git here: nothing to show
            File.WriteAllText(Path.Combine(repo, "a.txt"), "hello");
            Assert.True(Git(repo, "add a.txt") && Git(repo, "commit -q -m one"));

            File.SetLastWriteTimeUtc(Path.Combine(repo, "a.txt"), DateTime.UtcNow.AddMinutes(5));
            var index = Path.Combine(repo, ".git", "index");
            var before = File.GetLastWriteTimeUtc(index);

            var status = await GitService.ReadStatusAsync(repo);

            Assert.NotNull(status);
            Assert.Equal(before, File.GetLastWriteTimeUtc(index));
            Assert.False(File.Exists(index + ".lock"));
        }
        finally
        {
            try { Directory.Delete(repo, recursive: true); } catch { }
        }
    }

    private static bool Git(string folder, string arguments)
    {
        try
        {
            using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = folder,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            })!;
            git.WaitForExit();
            return git.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
public class NothingBeyondTests
{
    [Fact]
    public async Task Says_whether_the_worktree_holds_anything_the_commit_does_not()
    {
        var repo = Path.Combine(Path.GetTempPath(), "WorktreeHelper.Tests." + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(repo);
        try
        {
            if (Git(repo, "init -q") is null || Git(repo, "config user.email test@example.invalid") is null ||
                Git(repo, "config user.name test") is null) return; // no git here: nothing to show
            File.WriteAllText(Path.Combine(repo, "a.txt"), "one");
            Git(repo, "add a.txt"); Git(repo, "commit -q -m one");
            var first = Git(repo, "rev-parse HEAD")!.Trim();
            File.WriteAllText(Path.Combine(repo, "a.txt"), "two");
            Git(repo, "commit -q -am two");
            var second = Git(repo, "rev-parse HEAD")!.Trim();

            // At what was merged: nothing beyond it.
            Assert.True(await GitService.HasNothingBeyondAsync(repo, second));
            // A commit made after it: there is.
            Assert.False(await GitService.HasNothingBeyondAsync(repo, first));
            // A commit this clone has never seen cannot be said to hold everything.
            Assert.False(await GitService.HasNothingBeyondAsync(repo, new string('0', 40)));

            // Behind what was merged, which someone else pushed to: still nothing beyond it.
            Git(repo, $"checkout -q {first}");
            Assert.True(await GitService.HasNothingBeyondAsync(repo, second));
        }
        finally
        {
            try { Directory.Delete(repo, recursive: true); } catch { }
        }
    }

    [Fact]
    public async Task Freeing_detaches_the_worktree_so_its_branch_can_be_checked_out_elsewhere()
    {
        var repo = Path.Combine(Path.GetTempPath(), "WorktreeHelper.Tests." + Guid.NewGuid().ToString("N"));
        var other = repo + ".other";
        Directory.CreateDirectory(repo);
        try
        {
            if (Git(repo, "init -q -b main") is null || Git(repo, "config user.email test@example.invalid") is null ||
                Git(repo, "config user.name test") is null) return; // no git here: nothing to show
            File.WriteAllText(Path.Combine(repo, "a.txt"), "one");
            Git(repo, "add a.txt"); Git(repo, "commit -q -m one");
            var head = Git(repo, "rev-parse HEAD")!.Trim();
            Assert.NotNull(Git(repo, $"worktree add -q -b feature \"{other}\""));

            // Something uncommitted: refused, and still on its branch.
            File.WriteAllText(Path.Combine(other, "a.txt"), "changed");
            await Assert.ThrowsAsync<InvalidOperationException>(() => GitService.DetachAsync(other));
            Assert.Equal("feature", Git(other, "branch --show-current")!.Trim());

            // Discarding what was listed, and only that, lets it go.
            File.WriteAllText(Path.Combine(repo, "b.txt"), "new in main");
            Git(repo, "add b.txt"); Git(repo, "commit -q -m two");
            Git(other, "merge -q main");
            File.Delete(Path.Combine(other, "b.txt"));
            File.WriteAllText(Path.Combine(other, "c.txt"), "added");
            Git(other, "add c.txt");
            var listed = await GitService.ListUncommittedAsync(other);
            Assert.Equal(["a.txt:modified", "b.txt:deleted", "c.txt:added"],
                listed.Select(p => $"{p.Path}:{p.Change}").Order());
            await GitService.DiscardAsync(other, listed);
            Assert.Empty(await GitService.ListUncommittedAsync(other));
            Assert.Equal("one", File.ReadAllText(Path.Combine(other, "a.txt")));
            Assert.False(File.Exists(Path.Combine(other, "c.txt")));
            head = Git(other, "rev-parse HEAD")!.Trim();

            // Clean: detached at the same commit, and the branch is free to check out in the main one.
            await GitService.DetachAsync(other);
            Assert.Equal("", Git(other, "branch --show-current")!.Trim());
            Assert.Equal(head, Git(other, "rev-parse HEAD")!.Trim());
            Assert.NotNull(Git(repo, "switch -q feature"));
        }
        finally
        {
            Git(repo, $"worktree remove --force \"{other}\"");
            try { Directory.Delete(other, recursive: true); } catch { }
            try { Directory.Delete(repo, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Reads_every_kind_of_uncommitted_path()
    {
        const string z =
            "1 .M N... 100644 100644 100644 aaaa aaaa dir/a file.txt\0" +
            "1 .D N... 100644 100644 000000 bbbb bbbb b.txt\0" +
            "1 A. N... 000000 100644 100644 0000 cccc new.txt\0" +
            "2 R. N... 100644 100644 100644 dddd dddd R100 d.txt\0c.txt\0" +
            "1 .M SC.. 160000 160000 160000 eeee eeee sub\0" +
            "u UU N... 100644 100644 100644 100644 ffff gggg hhhh both.txt\0" +
            "? ud/\0" +
            "? untracked.txt\0";
        var list = GitService.ParseUncommitted(z);

        Assert.Equal(
            ["dir/a file.txt:modified", "b.txt:deleted", "new.txt:added", "d.txt:renamed", "sub:submodule",
             "both.txt:conflict", "ud/:untracked", "untracked.txt:untracked"],
            list.Select(p => $"{p.Path}:{p.Change}"));
        Assert.Equal("c.txt", list[3].OriginalPath);
        Assert.All(list.Take(6), p => Assert.True(p.IsTracked));
        Assert.All(list.Skip(6), p => Assert.False(p.IsTracked));
    }

    [Theory]
    [InlineData("")]
    [InlineData("HEAD")]
    [InlineData("abc1234")]
    [InlineData("--all")]
    [InlineData("e990cb137f1e28d37fee5dd7c9fca70f6746d3f4 --all")]
    [InlineData("E990CB137F1E28D37FEE5DD7C9FCA70F6746D3F4")]
    public void Only_a_full_commit_id_reaches_git(string text)
        => Assert.False(GitService.IsCommitId(text));

    [Fact]
    public void A_full_commit_id_is_one()
        => Assert.True(GitService.IsCommitId("e990cb137f1e28d37fee5dd7c9fca70f6746d3f4"));

    /// <summary>Runs git; its output, or null when it failed or is not there.</summary>
    private static string? Git(string folder, string arguments)
    {
        try
        {
            using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = folder,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            })!;
            var output = git.StandardOutput.ReadToEnd();
            git.WaitForExit();
            return git.ExitCode == 0 ? output : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}

public class DidNotStartTests
{
    [Fact]
    public void A_git_Windows_could_not_start_is_tried_once_more()
    {
        Assert.Equal(unchecked((int)0xC0000142), GitService.DidNotStart);
        Assert.True(GitService.ShouldRetry(GitService.DidNotStart, attempt: 0));
    }

    [Fact]
    public void Only_once()
        => Assert.False(GitService.ShouldRetry(GitService.DidNotStart, attempt: 1));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(128)]
    public void A_git_that_ran_and_failed_is_not_tried_again(int exitCode)
        => Assert.False(GitService.ShouldRetry(exitCode, attempt: 0));
}

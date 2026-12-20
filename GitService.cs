using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace WorktreeHelper;

public static class GitService
{
    /// <summary>Runs `git worktree list --porcelain` in <paramref name="repoPath"/> and parses the result.</summary>
    public static async Task<IReadOnlyList<Worktree>> ListWorktreesAsync(string repoPath, CancellationToken ct = default)
    {
        // ConfigureAwait(false): parsing walks the disk to map link targets back to the
        // names the user chose, which has no business running on the UI thread.
        var output = await RunGitAsync(repoPath, "worktree list --porcelain", ct).ConfigureAwait(false);
        // git reports link targets; show the paths under the folder the user actually picked.
        return Parse(output, LinkPaths.For(repoPath));
    }

    /// <summary>
    /// Reads the working-tree state of one worktree: how many paths differ from HEAD, and
    /// how far its branch has drifted from its upstream.
    /// </summary>
    /// <returns>Null when the state could not be read; the row then simply shows nothing.</returns>
    public static async Task<WorktreeStatus?> ReadStatusAsync(string worktreePath, CancellationToken ct = default)
    {
        try
        {
            var output = await RunGitAsync(worktreePath, "status --porcelain=v2 --branch", ct).ConfigureAwait(false);
            return ParseStatus(output);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// True when everything committed in the worktree is already in <paramref name="commit"/>:
    /// HEAD is that commit or behind it. False when there is more, and when it cannot be told,
    /// a commit this clone has never fetched for instance.
    /// </summary>
    public static async Task<bool> HasNothingBeyondAsync(string worktreePath, string commit, CancellationToken ct = default)
    {
        // A commit id from GitHub, and only one: it goes on git's command line.
        if (!IsCommitId(commit)) return false;
        try
        {
            var output = await RunGitAsync(worktreePath, $"rev-list --count {commit}..HEAD", ct).ConfigureAwait(false);
            return output.Trim() == "0";
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Frees a worktree: detaches it from its branch at the commit it is on, so that branch can
    /// be checked out in another worktree. No file changes and nothing is lost - the branch and
    /// its commits stay as they were, and checking the branch out again takes it back.
    /// </summary>
    /// <remarks>
    /// Refused while anything is uncommitted: those changes would stay in the folder and go
    /// along into whatever is started in it next. <see cref="ListUncommittedAsync"/> says what
    /// they are, and <see cref="DiscardAsync"/> clears them first when the user chooses to.
    /// Not cancellable once started, so a refresh can never end it partway.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Something is uncommitted, or git refused.</exception>
    public static async Task DetachAsync(string worktreePath)
    {
        var left = await ListUncommittedAsync(worktreePath).ConfigureAwait(false);
        if (left.Count > 0)
            throw new InvalidOperationException(
                $"Still uncommitted here: {string.Join(", ", left.Take(5).Select(p => p.Path))}{(left.Count > 5 ? $" and {left.Count - 5} more" : "")}.");
        await RunGitAsync(worktreePath, "switch --detach --quiet", CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>Every path in the worktree that differs from HEAD, untracked ones included.</summary>
    public static async Task<IReadOnlyList<UncommittedPath>> ListUncommittedAsync(string worktreePath)
        => ParseUncommitted(await RunGitAsync(worktreePath, "status --porcelain=v2 -z", CancellationToken.None).ConfigureAwait(false));

    /// <summary>
    /// Parses `git status --porcelain=v2 -z`: NUL-separated, so no path is quoted, and a rename
    /// is followed by the path it came from as an entry of its own.
    /// </summary>
    public static IReadOnlyList<UncommittedPath> ParseUncommitted(string porcelainZ)
    {
        var result = new List<UncommittedPath>();
        var entries = porcelainZ.Split('\0');
        for (var i = 0; i < entries.Length; i++)
        {
            var e = entries[i];
            if (e.Length < 2) continue;
            switch (e[0])
            {
                case '1':
                {
                    // 1 XY sub mH mI mW hH hI path
                    var f = e.Split(' ', 9);
                    if (f.Length < 9) continue;
                    result.Add(new(f[8], ChangeOf(f[1], f[2]), true));
                    break;
                }
                case '2':
                {
                    // 2 XY sub mH mI mW hH hI Xscore path, then NUL and the original path
                    var f = e.Split(' ', 10);
                    if (f.Length < 10) continue;
                    var from = i + 1 < entries.Length ? entries[++i] : null;
                    result.Add(new(f[9], f[2].StartsWith('S') ? "submodule" : f[8].StartsWith('C') ? "copied" : "renamed", true, from));
                    break;
                }
                case 'u':
                {
                    // u XY sub m1 m2 m3 mW h1 h2 h3 path
                    var f = e.Split(' ', 11);
                    if (f.Length < 11) continue;
                    result.Add(new(f[10], "conflict", true));
                    break;
                }
                case '?':
                    result.Add(new(e[2..], "untracked", false));
                    break;
            }
        }
        return result;
    }

    private static string ChangeOf(string xy, string sub) =>
        sub.StartsWith('S') ? "submodule" :
        xy[0] == 'A' ? "added" :
        xy.Contains('D') ? "deleted" :
        "modified";

    /// <summary>
    /// Throws away the given uncommitted paths, and only those: tracked ones go back to what HEAD
    /// has, and untracked ones go to the Recycle Bin, so a file git never had can still be had back.
    /// </summary>
    /// <exception cref="InvalidOperationException">git refused, or a file could not be moved.</exception>
    public static async Task DiscardAsync(string worktreePath, IReadOnlyList<UncommittedPath> paths)
    {
        var tracked = paths.Where(p => p.IsTracked)
            .SelectMany(p => p.OriginalPath is { } from ? new[] { p.Path, from } : [p.Path])
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (tracked.Count > 0)
            // The paths on stdin, so however many there are, none of them limits the command line.
            await RunGitAsync(worktreePath, "restore --source=HEAD --staged --worktree --pathspec-from-file=- --pathspec-file-nul",
                CancellationToken.None, stdin: string.Join('\0', tracked)).ConfigureAwait(false);

        var untracked = paths.Where(p => !p.IsTracked)
            .Select(p => Path.Combine(worktreePath, p.Path.TrimEnd('/').Replace('/', Path.DirectorySeparatorChar)))
            .ToList();
        if (untracked.Count > 0) RecycleBin.Send(untracked);
    }

    public static bool IsCommitId(string text) =>
        text.Length is 40 or 64 && text.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    /// <summary>Parses `git status --porcelain=v2 --branch` output.</summary>
    public static WorktreeStatus ParseStatus(string porcelain)
    {
        int changes = 0, ahead = 0, behind = 0;
        string? upstream = null;

        foreach (var raw in porcelain.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0) continue;

            if (line[0] == '#')
            {
                const string up = "# branch.upstream ";
                if (line.StartsWith(up, StringComparison.Ordinal))
                {
                    upstream = line[up.Length..].Trim();
                    continue;
                }

                // "# branch.ab +2 -1" — absent entirely when there is no upstream.
                const string ab = "# branch.ab ";
                if (!line.StartsWith(ab, StringComparison.Ordinal)) continue;
                foreach (var field in line[ab.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (field.Length < 2 || !int.TryParse(field[1..], out var n)) continue;
                    if (field[0] == '+') ahead = n;
                    else if (field[0] == '-') behind = n;
                }
                continue;
            }

            // Everything else is one path: changed (1/2), unmerged (u) or untracked (?).
            changes++;
        }

        return new WorktreeStatus(changes, ahead, behind, upstream);
    }

    /// <summary>True if the folder is inside a git working tree.</summary>
    /// <exception cref="GitNotFoundException">git is not installed, or not on PATH.</exception>
    public static async Task<bool> IsGitRepoAsync(string path, CancellationToken ct = default)
    {
        try
        {
            var r = await RunGitAsync(path, "rev-parse --is-inside-work-tree", ct).ConfigureAwait(false);
            return r.Trim() == "true";
        }
        catch (GitNotFoundException)
        {
            // Not something the chosen folder can be blamed for: let the caller say so.
            throw;
        }
        catch
        {
            return false;
        }
    }

    public static IReadOnlyList<Worktree> Parse(string porcelain, LinkPaths? links = null)
    {
        var result = new List<Worktree>();
        string? path = null, head = null, branch = null;
        bool detached = false, bare = false, locked = false, prunable = false;
        bool first = true;

        void Flush()
        {
            if (path is null) return;
            result.Add(new Worktree
            {
                Path = NormalizePath(path, links),
                Head = head ?? "",
                Branch = branch ?? "",
                IsDetached = detached,
                IsBare = bare,
                IsLocked = locked,
                IsPrunable = prunable,
                IsMain = first,
            });
            first = false;
            path = head = branch = null;
            detached = bare = locked = prunable = false;
        }

        foreach (var raw in porcelain.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0) { Flush(); continue; }

            if (line.StartsWith("worktree ", StringComparison.Ordinal))
            {
                Flush(); // safety if blank lines are missing
                path = line["worktree ".Length..];
            }
            else if (line.StartsWith("HEAD ", StringComparison.Ordinal))
                head = line["HEAD ".Length..];
            else if (line.StartsWith("branch ", StringComparison.Ordinal))
            {
                branch = line["branch ".Length..];
                const string prefix = "refs/heads/";
                if (branch.StartsWith(prefix, StringComparison.Ordinal)) branch = branch[prefix.Length..];
            }
            else if (line == "detached") detached = true;
            else if (line == "bare") bare = true;
            else if (line.StartsWith("locked", StringComparison.Ordinal)) locked = true;
            else if (line.StartsWith("prunable", StringComparison.Ordinal)) prunable = true;
        }
        Flush();
        return result;
    }

    private static string NormalizePath(string p, LinkPaths? links)
    {
        // git prints forward slashes on Windows; show native separators.
        p = p.Replace('/', Path.DirectorySeparatorChar);
        try { p = Path.GetFullPath(p); } catch { return p; }
        return links?.Prefer(p) ?? p;
    }

    /// <summary>
    /// The exit code of a program Windows could not start: its DLLs failed to initialise
    /// (STATUS_DLL_INIT_FAILED, 0xc0000142). Nothing to do with git or the repository - Windows
    /// short of room to set a console program up, with many processes running - and it passes.
    /// </summary>
    internal const int DidNotStart = unchecked((int)0xC0000142);

    /// <summary>Whether an exit code is worth one more try: the program never ran at all.</summary>
    internal static bool ShouldRetry(int exitCode, int attempt) => exitCode == DidNotStart && attempt == 0;

    /// <param name="stdin">
    /// Written to git's standard input, which is then closed. Only for pathspecs read from it, so
    /// with it every pathspec is taken literally: a file named with * or : is that file alone.
    /// </param>
    private static async Task<string> RunGitAsync(string workingDir, string args, CancellationToken ct, string? stdin = null)
    {
        for (var attempt = 0; ; attempt++)
        {
            var (exitCode, stdout, stderr) = await RunGitOnceAsync(workingDir, args, ct, stdin).ConfigureAwait(false);
            if (ShouldRetry(exitCode, attempt))
            {
                // A moment for whatever ran Windows short to pass.
                await Task.Delay(150, ct).ConfigureAwait(false);
                continue;
            }
            if (exitCode != 0)
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr) ? $"git exited with code {exitCode}" : stderr.Trim());
            return stdout;
        }
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunGitOnceAsync(string workingDir, string args, CancellationToken ct, string? stdin)
    {
        // Process.Start fails the same way for a missing folder as for a missing git, and
        // that would send someone off to reinstall git over a folder that was deleted.
        if (!Directory.Exists(workingDir))
            throw new DirectoryNotFoundException($"The folder is no longer there: {workingDir}");

        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = args,
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = stdin is not null,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            // No byte-order mark: git would take it as part of the first path.
            StandardInputEncoding = stdin is null ? null : new UTF8Encoding(false),
        };
        // The variables as Windows has them now, and git found on the PATH among them.
        FreshEnvironment.ApplyTo(psi);
        // Make git print paths without quoting/escaping non-ASCII characters.
        psi.Environment["LC_ALL"] = "C.UTF-8";
        // Reads never write. git status takes index.lock to save the index it refreshes on
        // the way, and a status ended partway - a refresh overtaken by the next one ends its git
        // at once - left that lock behind, and the worktree refusing every git command after it
        // until the file was deleted by hand. This is what the switch is for: tools that read a
        // repository in the background while the user works in it.
        psi.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        if (stdin is not null) psi.Environment["GIT_LITERAL_PATHSPECS"] = "1";

        Process proc;
        try
        {
            proc = Process.Start(psi) ?? throw new Win32Exception("git did not start.");
        }
        catch (Win32Exception ex)
        {
            throw new GitNotFoundException(ex);
        }

        using (proc)
        // Cancelling abandons the await but leaves git running, so end it with the wait.
        using (ct.Register(() => { try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { /* already gone */ } }))
        {
            var stdoutTask = proc.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = proc.StandardError.ReadToEndAsync(ct);
            if (stdin is not null)
            {
                await proc.StandardInput.WriteAsync(stdin).ConfigureAwait(false);
                proc.StandardInput.Close();
            }
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            var stdout = await stdoutTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);
            return (proc.ExitCode, stdout, stderr);
        }
    }
}

/// <summary>How far one worktree has drifted, for the marker on its row.</summary>
/// <param name="Changes">Paths that differ from HEAD, untracked files included.</param>
/// <param name="Ahead">Commits the branch has that its upstream does not.</param>
/// <param name="Behind">Commits the upstream has that the branch does not.</param>
/// <param name="Upstream">The upstream branch, e.g. "origin/main"; null when there is none.</param>
public readonly record struct WorktreeStatus(int Changes, int Ahead, int Behind, string? Upstream = null);

/// <summary>One path that keeps a worktree from being freed.</summary>
/// <param name="Path">As git gives it: from the worktree's root, with forward slashes; a folder ends in one.</param>
/// <param name="Change">In a word: modified, added, deleted, renamed, copied, conflict, submodule or untracked.</param>
/// <param name="IsTracked">Git has it, so discarding restores it; untracked ones are moved to the Recycle Bin.</param>
/// <param name="OriginalPath">For a rename or copy, the path it came from.</param>
public sealed record UncommittedPath(string Path, string Change, bool IsTracked, string? OriginalPath = null);

/// <summary>git could not be started at all, so nothing about the repository is known.</summary>
public sealed class GitNotFoundException(Exception inner)
    : Exception("Could not run git. Install Git for Windows and make sure it is on PATH.", inner);

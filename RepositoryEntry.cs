namespace WorktreeHelper;

/// <summary>One repository in the list Options keeps, as the user gave it.</summary>
public sealed class RepositoryEntry(string path)
{
    /// <summary>The folder as chosen, which may be through a symbolic link: it is kept that way.</summary>
    public string Path { get; } = path;

    /// <summary>The folder's own name, which Options shows it by and messages call it.</summary>
    public string Name => NameOf(Path);

    public static string NameOf(string path)
    {
        var name = System.IO.Path.GetFileName(path.TrimEnd('\\', '/'));
        // A drive's root has no name of its own.
        return name.Length > 0 ? name : path;
    }
}

/// <summary>What git said for one listed repository: its worktrees, or why there are none.</summary>
public sealed record RepositoryListing(RepositoryEntry Repository, IReadOnlyList<Worktree> Worktrees, string? Problem = null)
{
    /// <summary>
    /// One list of every repository's worktrees, in the order the repositories are listed,
    /// with the first row of each repository after the first marked to carry the line that
    /// separates it from the one above. Nothing above the first: the list starts right under
    /// the title bar, as it does with one repository.
    /// </summary>
    /// <remarks>
    /// A worktree already shown under an earlier repository is left out of a later one: two
    /// folders of the same repository would otherwise list every row twice.
    /// </remarks>
    public static List<Worktree> Combine(IReadOnlyList<RepositoryListing> listings)
    {
        var all = new List<Worktree>();
        foreach (var listing in listings)
        {
            var first = true;
            foreach (var wt in listing.Worktrees)
            {
                if (all.Any(w => string.Equals(w.Path, wt.Path, StringComparison.OrdinalIgnoreCase))) continue;
                wt.Repository = listing.Repository.Path;
                wt.StartsRepository = first && all.Count > 0;
                first = false;
                all.Add(wt);
            }
        }
        return all;
    }
}

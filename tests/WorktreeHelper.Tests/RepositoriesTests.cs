using System.Text.Json;
using WorktreeHelper;
using Xunit;

namespace WorktreeHelper.Tests;

public class RepositorySettingsTests
{
    [Fact]
    public void The_one_repository_of_an_older_file_becomes_the_list()
    {
        var settings = JsonSerializer.Deserialize<Settings>("""{ "LastRepoPath": "C:\\git\\mapcore" }""")!;

        Assert.Equal([@"C:\git\mapcore"], settings.Repositories);
    }

    [Fact]
    public void Saved_again_it_keeps_only_the_list()
    {
        var settings = JsonSerializer.Deserialize<Settings>("""{ "LastRepoPath": "C:\\git\\mapcore" }""")!;
        settings.Repositories.Add(@"D:\git\other");

        var json = JsonSerializer.Serialize(settings);
        var saved = JsonSerializer.Deserialize<Settings>(json)!;

        Assert.DoesNotContain("LastRepoPath", json);
        Assert.Equal([@"C:\git\mapcore", @"D:\git\other"], saved.Repositories);
    }

    [Fact]
    public void The_list_keeps_its_order()
    {
        var settings = JsonSerializer.Deserialize<Settings>("""{ "Repositories": [ "C:\\b", "C:\\a", "C:\\c" ] }""")!;

        Assert.Equal([@"C:\b", @"C:\a", @"C:\c"], settings.Repositories);
    }

    [Fact]
    public void A_file_with_neither_lists_nothing()
        => Assert.Empty(JsonSerializer.Deserialize<Settings>("{}")!.Repositories);
}

public class RepositoryListingTests
{
    private static Worktree Wt(string path) => new() { Path = path };

    private static RepositoryListing Listing(string repo, params string[] worktrees)
        => new(new RepositoryEntry(repo), worktrees.Select(Wt).ToList());

    [Fact]
    public void Worktrees_come_in_the_order_the_repositories_are_listed()
    {
        var all = RepositoryListing.Combine([
            Listing(@"D:\git\zeta", @"D:\git\zeta", @"D:\git\zeta2"),
            Listing(@"D:\git\alpha", @"D:\git\alpha"),
        ]);

        Assert.Equal([@"D:\git\zeta", @"D:\git\zeta2", @"D:\git\alpha"], all.Select(w => w.Path));
        Assert.Equal([@"D:\git\zeta", @"D:\git\zeta", @"D:\git\alpha"], all.Select(w => w.Repository));
    }

    [Fact]
    public void A_line_separates_each_repository_from_the_one_above_and_nothing_tops_the_first()
    {
        var all = RepositoryListing.Combine([
            Listing(@"D:\git\zeta", @"D:\git\zeta", @"D:\git\zeta2"),
            Listing(@"D:\git\alpha", @"D:\git\alpha", @"D:\git\alpha2"),
            Listing(@"D:\git\beta", @"D:\git\beta"),
        ]);

        Assert.Equal([false, false, true, false, true], all.Select(w => w.StartsRepository));
    }

    [Fact]
    public void One_repository_has_no_line()
    {
        var all = RepositoryListing.Combine([Listing(@"D:\git\zeta", @"D:\git\zeta", @"D:\git\zeta2")]);

        Assert.All(all, w => Assert.False(w.StartsRepository));
    }

    [Fact]
    public void A_worktree_listed_under_an_earlier_repository_is_not_listed_again()
    {
        // Two worktrees of the same repository, each added as a repository of its own.
        var all = RepositoryListing.Combine([
            Listing(@"D:\git\mapcore", @"D:\git\mapcore", @"D:\git\mapcore2"),
            Listing(@"D:\git\mapcore2", @"D:\git\MapCore", @"D:\git\mapcore2"),
            Listing(@"D:\git\other", @"D:\git\other"),
        ]);

        Assert.Equal([@"D:\git\mapcore", @"D:\git\mapcore2", @"D:\git\other"], all.Select(w => w.Path));
        Assert.Equal([false, false, true], all.Select(w => w.StartsRepository));
    }

    [Fact]
    public void A_repository_that_could_not_be_read_leaves_the_others()
    {
        var all = RepositoryListing.Combine([
            new RepositoryListing(new RepositoryEntry(@"E:\gone"), [], "No such folder: E:\\gone"),
            Listing(@"D:\git\alpha", @"D:\git\alpha"),
        ]);

        // The one that could be read is first on screen, so it has no line above it.
        Assert.Equal([@"D:\git\alpha"], all.Select(w => w.Path));
        Assert.False(all[0].StartsRepository);
    }

    [Fact]
    public void Folder_names_two_repositories_share_are_told_apart_from_their_own()
    {
        var all = RepositoryListing.Combine([
            Listing(@"D:\git\rubber-duck", @"D:\git\rubber-duck", @"D:\git\rubber-duck.worktrees\duck-bath"),
            Listing(@"D:\git\paper-boat", @"D:\git\paper-boat", @"D:\git\paper-boat.worktrees\Duck-Bath"),
        ]);

        var shared = Worktree.SharedNames(all);

        Assert.Equal(["duck-bath"], shared.Select(n => n.ToLowerInvariant()));
        Assert.Contains("DUCK-BATH", shared);       // whatever the case, as Windows names folders
        Assert.DoesNotContain("rubber-duck", shared);
    }

    [Fact]
    public void One_repository_shares_no_names()
        => Assert.Empty(Worktree.SharedNames(RepositoryListing.Combine([Listing(@"D:\git\a", @"D:\git\a", @"D:\git\a2")])));

    [Fact]
    public void A_drive_root_is_named_by_its_path()
        => Assert.Equal(@"D:\", new RepositoryEntry(@"D:\").Name);
}

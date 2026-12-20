using System.Windows;

namespace WorktreeHelper;

/// <summary>
/// Shows what is uncommitted in a worktree the user asked to free. <see cref="Window.ShowDialog"/>
/// is true when they chose to discard it all and free the worktree.
/// </summary>
public partial class FreeWorktreeWindow : Window
{
    public FreeWorktreeWindow(Window owner, Worktree worktree, IReadOnlyList<UncommittedPath> paths)
    {
        InitializeComponent();
        Owner = owner;
        Icon = owner.Icon;
        Title = $"Free {worktree.Name}";

        var count = paths.Count == 1 ? "1 uncommitted path" : $"{paths.Count} uncommitted paths";
        Headline.Text = $"{worktree.Name} has {count}.";

        var untracked = paths.Count(p => !p.IsTracked);
        var tracked = paths.Count - untracked;
        var what = (tracked, untracked) switch
        {
            (> 0, > 0) => "Changed files go back to what was last committed, which cannot be undone, and untracked ones go to the Recycle Bin.",
            (> 0, 0) => "Changed files go back to what was last committed. This cannot be undone.",
            _ => "Untracked files go to the Recycle Bin.",
        };
        Detail.Text = $"Freeing it detaches it from {worktree.Branch}, and these would come along into whatever is started in it next. " +
                      $"Discard them to free it? {what}";
        Paths.ItemsSource = paths;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // The same caption as the rest of the app, rather than the Windows accent.
        TitleBar.Match(this);
    }

    private void Discard_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}

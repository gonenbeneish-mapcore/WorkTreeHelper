using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WorktreeHelper;

/// <summary>
/// The app's options. It holds no state of its own: its controls are bound to the main
/// window's properties, which save and apply as they change.
/// </summary>
public partial class OptionsWindow : Window
{
    private readonly MainWindow _owner;

    public OptionsWindow(MainWindow owner)
    {
        InitializeComponent();
        _owner = owner;
        // Owned, so it stays above the main window even when that one is pinned on top.
        Owner = owner;
        DataContext = owner;
        Icon = owner.Icon;

        AndroidProjectBox.Text = owner.AndroidProjectPath;
        // Filling the box is not typing in it.
        _androidProjectPause.Stop();
        _androidProjectPause.Tick += (_, _) => ApplyAndroidProject();
    }

    /// <summary>How long typing must stop for before the folder is looked for.</summary>
    private readonly DispatcherTimer _androidProjectPause = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private void AndroidProjectBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _androidProjectPause.Stop();
        _androidProjectPause.Start();
    }

    /// <summary>The folder as typed goes to the main window, which looks for it in every worktree.</summary>
    private void ApplyAndroidProject()
    {
        _androidProjectPause.Stop();
        _owner.AndroidProjectPath = AndroidProjectBox.Text;
    }

    /// <summary>Done typing: applied, and shown the way it is kept.</summary>
    private void AndroidProjectBox_LostFocus(object sender, RoutedEventArgs e)
    {
        ApplyAndroidProject();
        if (AndroidProjectBox.Text != _owner.AndroidProjectPath) AndroidProjectBox.Text = _owner.AndroidProjectPath;
        _androidProjectPause.Stop();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // The same caption as the window it belongs to, rather than the Windows accent.
        TitleBar.Match(this);

        // Windows plays its open animation the moment the window is shown, and this one is
        // tall and takes a while to draw its first frame: measured, the animation was over
        // in some 30 ms, most of it spent on a window with nothing in it yet, and the
        // options simply appeared. So it is shown cloaked, and once it has drawn itself a
        // picture of it opens out in its place (WindowFlight.Zoom) and it is uncovered.
        _hwnd = new WindowInteropHelper(this).Handle;
        if (WindowFlight.Wanted)
        {
            WindowFlight.SetSystemTransitions(_hwnd, false);
            WindowFlight.Cloak(_hwnd, true);
            _opening = true;
        }
    }

    private IntPtr _hwnd;

    /// <summary>Still cloaked, or opening out: it has not yet been uncovered.</summary>
    private bool _opening;

    /// <summary>Closing in on the gear: the window is still there, under the animation.</summary>
    private bool _closingIn;

    /// <summary>The animation is over and this close is the real one.</summary>
    private bool _closeNow;

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (_opening) _ = OpenOutAsync();
    }

    private async Task OpenOutAsync()
    {
        try
        {
            // Rendered is not yet presented: a pass at the lowest priority, after the frame,
            // so the picture is of the options and not of an empty window.
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            // Out of the gear that was clicked, when it is there to come out of.
            var flight = WindowFlight.ZoomLive(_hwnd, opening: true, _owner.OptionsButtonBounds());
            await flight.Arrived;
            WindowFlight.Cloak(_hwnd, false);
            flight.Release();
        }
        finally
        {
            // Whatever happened, it is not left invisible.
            WindowFlight.Cloak(_hwnd, false);
            _opening = false;
        }
    }

    /// <summary>The window has closed, and cannot own a dialog any more.</summary>
    private bool _closed;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Closed before typing paused long enough for it to apply.
        if (_androidProjectPause.IsEnabled) ApplyAndroidProject();
        base.OnClosing(e);

        // Closing as the user asked: a picture of it closes in on itself first, and it closes
        // for real underneath. Never while the app itself is going, which must not wait.
        if (e.Cancel || _closeNow || _owner.IsExiting) return;
        // Already closing in: any other request to close waits for it. One press of Esc asks
        // twice — the Close button is the cancel button, which closes the dialog itself, and
        // its click closes it too — and the second used to go straight through, closing the
        // window under its own animation: one white frame, then nothing.
        if (_closingIn)
        {
            e.Cancel = true;
            return;
        }
        if (_opening || !WindowFlight.Wanted) return;
        e.Cancel = true;
        _closingIn = true;
        _ = CloseInAsync();
    }

    private async Task CloseInAsync()
    {
        // Back into the gear, wherever the window is now.
        var flight = WindowFlight.ZoomLive(_hwnd, opening: false, _owner.OptionsButtonBounds());
        try
        {
            await flight.Shown;
            // Out of sight, while the compositor goes on drawing it for the thumbnail.
            WindowFlight.Cloak(_hwnd, true);
            await flight.Arrived;
        }
        finally
        {
            flight.Release();
            _closeNow = true;
            Close();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        // A closed window can outlive its closing by a long way, and while it holds the main
        // window as its data it is still bound to every option, answering each change.
        DataContext = null;
        base.OnClosed(e);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    // Checked also fires when the binding ticks a button to show the setting; the properties
    // ignore a value they already hold, so that costs nothing.
    private void Tray_Checked(object sender, RoutedEventArgs e) => _owner.LivesInTaskbar = false;
    private void Taskbar_Checked(object sender, RoutedEventArgs e) => _owner.LivesInTaskbar = true;
    private void Packed_Checked(object sender, RoutedEventArgs e) => _owner.AlignColumns = false;
    private void Columns_Checked(object sender, RoutedEventArgs e) => _owner.AlignColumns = true;

    // ---- Repositories -------------------------------------------------------
    //
    // Put in order by dragging. The repository moves through the list as the pointer passes
    // the others, so where it will land is where it already is, and the main window lists the
    // worktrees again once, when it is let go, rather than at every step of the way.

    /// <summary>Where the button went down on a repository, until it moves far enough to be a drag.</summary>
    private Point? _pressedAt;
    private RepositoryEntry? _pressed;

    /// <summary>The repository a point in the list is over, and its row.</summary>
    private RepositoryEntry? RepositoryAt(DependencyObject? source)
        => ItemsControl.ContainerFromElement(RepoList, source) is ListBoxItem { DataContext: RepositoryEntry entry } ? entry : null;

    private static bool IsInButton(DependencyObject? source)
    {
        for (var at = source; at is not null and not ListBoxItem; at = VisualTreeHelper.GetParent(at))
            if (at is ButtonBase) return true;
        return false;
    }

    private void RepoList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        // The remove button is pressed, not dragged.
        _pressed = IsInButton(source) ? null : RepositoryAt(source);
        _pressedAt = _pressed is null ? null : e.GetPosition(RepoList);
    }

    private void RepoList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_pressed is not { } dragged || _pressedAt is not { } start) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _pressed = null;
            return;
        }

        var moved = e.GetPosition(RepoList) - start;
        if (Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance &&
            Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance) return;

        _pressed = null;
        _pressedAt = null;
        RepoList.SelectedItem = dragged;
        RepositoryEntry[] before = [.. _owner.Repositories];
        var result = DragDropEffects.None;
        try
        {
            // Returns once it is let go, wherever that is.
            result = DragDrop.DoDragDrop(RepoList, new DataObject(typeof(RepositoryEntry), dragged), DragDropEffects.Move);
        }
        finally
        {
            // Escape, or let go anywhere but the list: everything goes back where it was.
            if (result != DragDropEffects.Move)
                for (var i = 0; i < before.Length; i++) _owner.MoveRepositoryTo(before[i], i);
            if (!before.SequenceEqual(_owner.Repositories)) _owner.RepositoriesReordered();
            Select(dragged);
        }
    }

    private void RepoList_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;

        // A folder from Explorer, to add.
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Link;
            return;
        }
        if (e.Data.GetData(typeof(RepositoryEntry)) is not RepositoryEntry dragged)
        {
            e.Effects = DragDropEffects.None;
            return;
        }
        e.Effects = DragDropEffects.Move;

        // Near the top or the bottom of a list longer than its box, it scrolls on.
        if (FindScroller(RepoList) is { } scroller)
        {
            var y = e.GetPosition(RepoList).Y;
            if (y < 14) scroller.LineUp();
            else if (y > RepoList.ActualHeight - 14) scroller.LineDown();
        }

        // Below the last one is the end of the list.
        var target = RepositoryAt(e.OriginalSource as DependencyObject);
        var to = target is not null ? _owner.Repositories.IndexOf(target) : _owner.Repositories.Count - 1;
        if (target is null && e.GetPosition(RepoList).Y < 8) to = 0;
        _owner.MoveRepositoryTo(dragged, to);
    }

    private async void RepoList_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        // A repository dragged within the list is already where it was let go; saying Move is
        // what tells the drag it landed, rather than being let go somewhere else.
        if (e.Data.GetDataPresent(typeof(RepositoryEntry)))
        {
            e.Effects = DragDropEffects.Move;
            return;
        }
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
        foreach (var path in paths)
        {
            var folder = System.IO.Directory.Exists(path) ? path : System.IO.Path.GetDirectoryName(path);
            if (folder is not null) Select(await _owner.AddRepositoryAsync(folder));
        }
    }

    /// <summary>Alt+Up and Alt+Down move the selected repository, for the keyboard.</summary>
    private void RepoList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Alt || e.SystemKey is not (Key.Up or Key.Down)) return;
        if (RepoList.SelectedItem is not RepositoryEntry selected) return;
        e.Handled = true;

        var to = _owner.Repositories.IndexOf(selected) + (e.SystemKey == Key.Up ? -1 : 1);
        if (to < 0 || to >= _owner.Repositories.Count) return;
        _owner.MoveRepositoryTo(selected, to);
        _owner.RepositoriesReordered();
        Select(selected);
        // Keeps the keyboard on the row it moved with.
        (RepoList.ItemContainerGenerator.ContainerFromItem(selected) as ListBoxItem)?.Focus();
    }

    private static ScrollViewer? FindScroller(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollViewer scroller) return scroller;
            if (FindScroller(child) is { } found) return found;
        }
        return null;
    }

    /// <summary>Selects a repository and brings it into view, as the one just added or moved.</summary>
    private void Select(RepositoryEntry? repository)
    {
        if (repository is null || _closed) return;
        RepoList.SelectedItem = repository;
        RepoList.ScrollIntoView(repository);
    }

    private void RemoveRepository_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is RepositoryEntry repository) _owner.RemoveRepository(repository);
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
        => Select(await _owner.BrowseForRepositoryAsync(this));

    /// <summary>
    /// Adds the repository at the typed path. A path that fails leaves the message under the
    /// box and the text as typed, to be corrected; one that works empties the box and is
    /// selected in the list.
    /// </summary>
    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        AddButton.IsEnabled = false;
        try
        {
            if (await _owner.AddRepositoryAsync(PathBox.Text) is { } added)
            {
                PathBox.Clear();
                Select(added);
            }
        }
        finally
        {
            AddButton.IsEnabled = true;
        }
    }

    /// <summary>
    /// A button that opens a program, ticked or unticked. Ticking one whose program is not on
    /// this computer offers to find the exe; declined, the box goes back to unticked.
    /// </summary>
    private async void Tool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { Tag: ExternalTool tool } box) return;

        if (box.IsChecked != true)
        {
            tool.Wanted = false;
            return;
        }

        box.IsEnabled = false;
        try
        {
            // A fresh look first: it may have been installed since, or the first look at
            // startup may not have finished.
            await _owner.LocateToolsAsync();
            // Options may have been closed while that looked, and a closed window cannot own
            // the dialog that asks for the program: WPF throws, and nothing would catch it.
            if (tool.Found || (!_closed && LocateByHand(tool))) tool.Wanted = true;
        }
        finally
        {
            box.IsEnabled = true;
            // The click ticked the box itself; this puts back whatever is true now, which is
            // unticked when the program was not found.
            BindingOperations.GetBindingExpression(box, ToggleButton.IsCheckedProperty)?.UpdateTarget();
        }
    }

    /// <summary>Says the program is missing, and lets the user point at its exe.</summary>
    private bool LocateByHand(ExternalTool tool)
    {
        if (new ProgramNotFoundWindow(this, tool).ShowDialog() != true) return false;

        var dialog = new OpenFileDialog
        {
            Title = $"Locate {tool.ExeName}",
            Filter = $"{tool.ExeName}|{tool.ExeName}|Programs (*.exe)|*.exe",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) != true) return false;

        tool.Choose(dialog.FileName);
        return true;
    }
}

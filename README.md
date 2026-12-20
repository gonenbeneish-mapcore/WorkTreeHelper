# Worktree Helper

Every folder your project is checked out into, in one small window, with a button to open each
one where you work.

![The window listing five worktrees of a project, each with its branch, what is uncommitted or unpushed in it, and its row of buttons](docs/screenshot.png)

## What it is

Git can have the same project checked out into several folders at once — typically one per
branch, so you can leave one thing half-finished and pick up another without putting it away
first. Those folders are called **worktrees**, and after a week or two it is easy to forget
which ones you have and what you left in them.

This lists them. One row each: the folder's name, the branch it is on, and — only when there is
something to say — a dot with the number of files you have changed and `↑`/`↓` counts for
commits not yet pushed or pulled. **A quiet row means nothing is waiting in it.**

## Using it

**Point it at your project.** The first run opens **Options** for you: press **Browse…** and
pick the folder, or drag it onto the window. Any folder inside the project will do; it finds
the rest by itself. It remembers, so this is a first-run thing. Working on more than one
project? Add each of them: the window lists every project's worktrees in turn, with a line
between one project and the next.

**Open one.** The buttons at the right of each row, in order, each showing the icon of what it
opens. An accent ring round VS Code, Git Extensions, Visual Studio or Android Studio means that
one already has the worktree open, and clicking it brings that window forward rather than opening another.

| Button | Opens |
|---|---|
| VS Code | **VS Code.** Double-clicking the row does the same. |
| Terminal | A **terminal** in that folder: Windows Terminal, or PowerShell without it. |
| Explorer | That folder in **File Explorer**. |
| Git Extensions | **Git Extensions**, on that worktree's history. Only where Git Extensions is installed. |
| Visual Studio | **Visual Studio** — only for projects set up for it, and where Visual Studio is installed, which is why it is not in the picture; see [The Visual Studio button](#the-visual-studio-button). With a folder on it, the folder mode. |
| Android Studio | The worktree's Android project in **Android Studio**, `MapCore\Android\Test\McAndroidTester` unless Options says otherwise — only for worktrees that have it, and where Android Studio is installed; see [The Android Studio button](#the-android-studio-button). |
| GitHub | The **pull request** for that branch, in your browser, with a dot saying how it stands; see [The pull request button](#the-pull-request-button). Only on branches that have one. |

Any of them can be turned off in **Options**. **Right-click a row** for the same things, whether
their buttons are showing or not, plus **Copy path** and **Copy branch name**. Hovering a row
shows its full path, and hovering the counts says what they mean in words.

**Free one you are done with.** Git lets a branch be checked out in only one worktree at a time,
so a finished worktree still holding its branch — or `main` — keeps every other one from having
it. **Detach branch** on the row's right-click menu detaches it from its branch at the
commit it is on (`git switch --detach`): no files change, and the branch and its commits stay as
they were. The row then wears an accent **free** tag, dimmed, ready for whatever comes next —
check out or create a branch in it as usual. Anything uncommitted would come along into the next
piece of work, so if there is some it lists it first, path by path, and offers **Discard and
free**: changed files go back to what was last committed, and untracked ones go to the Recycle
Bin. **Cancel** leaves everything as it was. Any detached worktree with nothing uncommitted shows
as free, however it got that way.

## Where it lives

Options asks where you want it: the **taskbar** or the **system tray**. One or the other —
and it can be changed at any time.

| | System tray | Taskbar |
|---|---|---|
| Where to find it | Icon in the notification area | A taskbar button, and Alt+Tab |
| Clicking it | Shows and hides the window | Minimises and restores the window |
| Its menu | Right-click the icon: the worktrees, so one can be opened without the window appearing at all | Click the icon in the title bar, or right-click the title bar |
| Minimising | No need: closing puts it away | The minimise button beside Close, or `Esc` |
| Closing the window | Puts it away; **Exit** on the menu quits | Quits the app |

To change your mind, open **Options** (the gear in the title bar, or on that menu). It applies
straight away.

## Options

The gear in the title bar opens them; every change applies as you make it.

![The Options window: the list of repositories with Browse and Add, where the app lives, whether a second Visual Studio is allowed, which buttons the rows carry, and how they are laid out](docs/options.png)

| Option | Choices |
|---|---|
| **Repositories** | The ones listed, in the order the window shows their worktrees. **Browse…** to add one, or type its path and press **Add** — the way to add one through a symbolic link; dropping a folder on the window or on the list adds it too. **Drag** one by its grip to put it elsewhere in the order (or **Alt+↑**/**Alt+↓**), and its **✕** takes it off the list without touching anything on disk. |
| **Where it lives** | **System tray** (the default) or **Taskbar** — see above. |
| **Start with Windows** | Off by default. On, Windows starts it as you sign in, the same as opening it yourself: in the tray or on the taskbar, whichever **Where it lives** says. It is an entry under your own `Run` key, so it needs no administrator, and Task Manager's **Startup apps** lists it as *Worktree Helper* and can turn it off, which this box then shows. Moved, the app takes the entry with it the next time it starts; a copy run with a settings file of its own (`WORKTREEHELPER_SETTINGS`) never takes it over that way, only by having its box ticked. |
| **Visual Studio** | *Allow a second Visual Studio on the same worktree* (on by default): once the solution or the folder is open, the row offers the other one too. Off: it only offers to bring back the one that is open, and while nothing is, the button skips the menu and generates the solution and opens it — the row's right-click menu still offers the folder. |
| **Android Studio** | The Android project's folder in each worktree, from the worktree's root: `MapCore\Android\Test\McAndroidTester` by default. A full path pasted from one worktree is made relative to it. It applies as you type, once you pause, and the rows gain or lose the button to match. |
| **Buttons** | Which of the seven buttons the rows carry, each shown with its icon; all of them by default. VS Code, Git Extensions, Visual Studio and Android Studio are unticked on a computer that does not have them, and ticking one then offers to **Locate** its `.exe` yourself, which is remembered. A button turned off is still on the row's right-click menu. |
| **Layout** | **Packed** (the default): each row’s buttons sit together, so the window is as small as it can be. **In columns**: each kind of button keeps its own column down the list, so every pull request button lines up, with a gap in a row that has none. |

## Install

Grab `WorkTreeHelper-V*.zip` from the releases and unzip `WorktreeHelper.exe` anywhere — there
is no installer, and the app writes only `%APPDATA%\WorktreeHelper\settings.json` — and, if you
turn on **Start with Windows**, its entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

It needs:

| Requirement | Why |
|---|---|
| **.NET 10 Desktop Runtime**, x64 | The exe is ~500 KB: it carries the app, not the runtime. The *Desktop* runtime, not the plain one — this is WPF. <https://dotnet.microsoft.com/download/dotnet/10.0> |
| **`git` on PATH** | Every listing is `git worktree list` / `git status` under the hood. |
| Windows 10 or 11, x64 | Published `win-x64`. |

VS Code, Git Extensions, Visual Studio and Android Studio are optional — a button whose program is missing does
not appear, and one installed somewhere unusual can be pointed at in Options. Without VS Code's
button, double-clicking a row still tries `code` on PATH. The terminal button falls back to
PowerShell without Windows Terminal. The exe is unsigned, so Windows shows a SmartScreen prompt
the first time (**More info** → **Run anyway**).

## Updating

It asks GitHub for the latest release at startup, whenever you press **Refresh**, and once a day
otherwise. When there is a newer one it says so: a notice under the title bar naming the version,
with **Install** on it, gone after a few seconds — and a button carrying that version stays at
the front of the title bar. Either one fetches the release, puts the new exe where this one
lives, and restarts into it.

Nothing is disturbed until the download has arrived and the exe inside it reports the version the
release claims, so a failed or interrupted update leaves the app as it was; the copy it replaces
is kept as `WorktreeHelper.exe.old` until the next start. Drafts and pre-releases are never
offered, and a check that finds nothing says nothing. Updating needs write access to wherever the
exe sits, so a copy under `Program Files` will report that it cannot install itself.

The check signs in to GitHub where this machine already keeps a token — the same places the
[pull request button](#the-pull-request-button) looks — because anonymous calls share 60 an hour
with everyone on the same network, and an office can use them up; signed in, each person has
5,000. With no token it asks anonymously, and a token GitHub refuses is dropped and the check asked
again without it. A check GitHub turns away is no answer, not an answer of nothing new.

## Other things worth knowing

- **One instance.** Launching it again shows the copy already running.
- **It sizes itself** to the list, capped to the monitor, and parks in the corner by the
  notification area until you move it — then it remembers where you put it. It opens at once as
  its title bar, so it can be moved or closed straight away, and slides to size once the list has
  been read; every later change of size slides too.
- **The pin** keeps the window above other windows, and survives a restart.
- **The icon follows your theme**: a dark disc on a light taskbar, a pale one on a dark
  taskbar, so it stays findable either way. Clicking it in the title bar opens the app’s
  menu. The title bar itself says which version this is.
- WPF on .NET 10 with the Fluent theme, following the Windows light/dark setting live, and
  Per-Monitor V2 DPI aware. Built for Windows 11; on Windows 10 the title-bar colour and
  rounded corners simply do not apply.

## Build

Requires the .NET 10 SDK (bundled with Visual Studio 2026, or from
<https://dotnet.microsoft.com/download>) and `git` on PATH.

```bat
build.cmd
```

which is `dotnet publish` into `dist\WorktreeHelper.exe`, framework-dependent and single-file.
For development, `dotnet run` or open `WorktreeHelper.csproj`.

```powershell
tools\make-icon.ps1
```

redraws `app.ico` and `app-dark.ico` — the two colourways — at every size the shell asks
for. Drawn at each size rather than scaled down from one large bitmap, so 16px stays sharp.

```bat
test.cmd
```

covers the parsers, the update service and its sign-in, the symbolic-link rewriting, the options
and the button choices, pull requests, what's new and the icon's frame picking — the places the
bugs actually were. The link tests build junctions in `%TEMP%`, which needs no elevation; where even
that is refused they assert nothing rather than failing on the environment.

```powershell
tools\make-demo-repo.ps1
```

builds `demo\rubber-duck`, which git ignores: a throwaway repository whose worktrees
are each left in a different state — clean, files open, commits to push, commits to pull, merged —
which is what the picture at the top of this file is of. Handy for trying a change against
something other than your own work. `-VisualStudio` gives two of the rows a stand-in Visual Studio
script so the Visual Studio buttons show, `-Root` and `-Name` put it elsewhere, and `-Remove` takes it
away again.

```powershell
tools\screenshots.ps1
```

retakes the README's two pictures from that repository: it builds it afresh, runs the app
against it and captures the main window and Options. The copy it runs has a settings file of its
own (`WORKTREEHELPER_SETTINGS`), and with it its own single-instance lock, so a copy you have
running is left alone. It runs in demo mode (`WORKTREEHELPER_DEMO=1`), which gives the picture a
pull request with failing checks, an approved one, a merged one and two windows marked open, since the demo repository has no GitHub remote and
nothing open, and skips the update check. The pictures come out at the display scaling of the
machine; the README's are at 125%.

```powershell
tools\release.ps1 -DryRun
tools\release.ps1
```

publishes the version `WorktreeHelper.csproj` names. Set `<Version>` and write that version's
section at the top of `CHANGELOG.md`, commit everything else, and run it. It checks first — not
already tagged, a changelog section with something in it, `main` on GitHub not moved on, nothing
else uncommitted, `gh` signed in, the tests passing — then retakes the pictures, commits
"Release *version*" with the changelog, version and pictures, builds and zips the exe, pushes to
`main`, tags it and publishes the GitHub release with the changelog section as its text.
`-DryRun` stops after the pictures, with nothing committed or published.

## Symbolic links and junctions

A folder reached through a link has two names — `C:\git\repo` may be a link to `D:\git\repo` —
and git always reports the target. Typing the path, in **Options**, is the way to pick the link itself, because
the folder browser resolves links and can only ever hand back the target. When the chosen folder
is reached through one, the worktree paths are rewritten back through it
([`LinkPaths.cs`](LinkPaths.cs)), so the list and everything the buttons launch use the name you
picked. Each rewritten path is checked to be a real second name for that folder; anything outside
the link keeps the path git gave.

## The Visual Studio button

Opt-in by convention rather than configuration: a worktree whose root holds
**`CreateVS-2026.bat`** gets Visual Studio buttons, where Visual Studio is installed or has been
located in Options. Repositories without such a script show nothing there, which is why the rest
of the app works anywhere.

While nothing has the worktree open, one button asks which way in is wanted:

- **Generate the solution and open it** — runs the script, in a visible console, since it takes
  minutes, prints progress and can stop for input. Its working directory is the worktree, which
  is where it builds. The script opens the IDE itself when it finishes.
- **Open this folder in Visual Studio** — hands the worktree to `devenv` as a folder, for the
  builds configured through CMake. Visual Studio is located through `vswhere`, which ships with
  its installer, rather than by guessing at a path.

Once either way is open, that single button becomes one per way: the open one carries the accent
ring and focuses its window, the other starts the second instance with no further asking. Two instances on one
worktree — the Windows solution and the folder — is a supported way to work. With **a second
Visual Studio** turned off in Options, only the open one's button stays, and all it does is
bring that window forward.

Which is which comes from the **Running Object Table** rather than window titles: every worktree
generates a solution of the same name, so the captions are identical, and a custom title template
can leave the folder's name out entirely. The automation object instead names what it has open —
`…\mapcore2\VS\MapCore.slnx` for a solution, `…\mapcore2` for a folder — which carries both the
worktree and the mode. An instance running elevated while this app is not cannot be seen, since
the two do not share a Running Object Table.

## The Android Studio button

A worktree that has an Android project where Options says — **`MapCore\Android\Test\McAndroidTester`**
from the worktree's root, unless changed — gets an Android Studio button, where Android Studio is
installed or has been located in Options. A project is a folder with a Gradle build in it,
`settings.gradle` or `build.gradle` (or their `.kts` forms), so an empty folder setting, which is
the worktree's root, puts the button only on worktrees that are Android projects themselves.
Android Studio is found through the folder its installer records in the registry, or under
`Program Files\Android` or `%LOCALAPPDATA%\Programs`. The button opens that project folder; an
Android Studio already running takes it into a window of its own.

Once the project is open the button carries the accent ring, and clicking it brings that window
forward. Which worktree a window belongs to takes two sources, since every worktree's project has
the same name and Android Studio offers nothing like Visual Studio's Running Object Table, nor a
command line that names more than the first project it started with:

- **The window's title**, `McAndroidTester – MainActivity.java`, which names the project but not
  where it is — unless two projects of the same name are open at once, when Android Studio adds
  each one's path: `McAndroidTester [D:\git\mapcore2\…\McAndroidTester] – …`.
- **Android Studio's own list of recent projects**, `recentProjects.xml` in its settings folder
  under `%APPDATA%\Google`, which marks each project it has open. A title without a path is
  matched to the project of that name marked open there, and opened since Android Studio started,
  because one that was killed rather than closed leaves its projects marked open.

Android Studio writes that list when it gets round to it, usually as you switch away from it, so a
project just opened may take a moment to be marked.

## The pull request button

A worktree whose branch has an open pull request gets a button carrying GitHub's mark at the end
of its row, which opens it in the default browser. A badge on the mark's corner says how the
request stands:

| Badge | Means |
|---|---|
| Hollow green tick | Approved, with nothing failing: waiting to be merged. |
| Filled green tick | Merged — see below. |
| Hollow red cross | Checks are failing, or a reviewer asked for changes: it can still be put right. |
| Filled red cross | Closed without merging. |
| Amber question mark | Review comments not yet resolved. |
| Grey clock | Its checks are still running. |
| Faded mark | A draft. It can carry a badge too. |
| None | In review, nothing failing: nothing to do yet. |

Hollow means it can still change; filled means it is settled. Where more than one applies, the
first in this order shows: merged, closed, failing, unresolved comments, running, approved. The
question mark counts review conversations — comments on the code, which GitHub lets you resolve —
not the PR's general comments, which cannot be.

Hovering the button names and numbers the request and says the same in words: checks failing,
running or passing; approved, or changes requested; how many conversations are
unresolved; merged or closed, and when.
A merged or closed request stays on the button only while nothing has been committed in the
worktree since; an open one on the same branch always comes first.

**Merged branches.** Once a branch's pull request has been merged, and the worktree holds nothing
that was not in it, the row says **merged** beside the branch and greys the branch name: the
worktree can be reused or removed. "Nothing that was not in it" is asked of git — the worktree's
`HEAD` is the commit that was merged, or behind it — rather than whether the branch is in `main`,
which a squash merge never makes true and a branch just made from `main` always does. Commit
again on the branch and the tag goes.

When GitHub does not answer a refresh - nothing within 15 seconds, no connection, a server
error - the marks stay as it last gave them, and a warning sign in the title bar says so and how
old they are; clicking it tries again. A GitHub that refuses, as a private repository does
without a token, is not a failure and says nothing. Pull requests from forks are left out, even
when their branch has the same name as one of yours.

The checks, the review and the merges come from one GraphQL query per refresh, asking only about
the branches the worktrees are on. GraphQL takes no anonymous calls, so without a token (below) a
public repository still gets its buttons, from the REST list of open pull requests, but no badges
and no merged tags.

The repository is taken from `remote.origin.url`, so this needs no configuration and nothing
installed — but a **private** repository needs a token to read, and the app will not ask you for
one. It looks in `GH_TOKEN`, `GITHUB_TOKEN`, then `gh auth token` if the GitHub CLI happens to be
installed, then git's own credential helper, which is invoked with `credential.interactive=false`
and `GIT_TERMINAL_PROMPT=0` so that a machine with nothing stored cannot be made to raise a
sign-in dialog by a background refresh ([`GitHubToken.cs`](GitHubToken.cs), which the update check
uses too). Where none of those answer, no buttons appear. A public repository needs none of it.

> VS Code exposes no API for "which folders are open", and its process list only ever names the
> folder the *first* window was launched with, so that detection matches window titles instead,
> as it does for Git Extensions, whose title is `folder (branch) - Git Extensions`.
> Because `window.title` is user-configurable, every `" - "`-separated segment is compared
> against the worktree's folder name rather than assuming the default template. Two folders
> sharing a leaf name are therefore indistinguishable.

## Files

| File | Purpose |
|------|---------|
| `App.xaml(.cs)` | Fluent theme following the OS theme; the single-instance gate; the GitHub mark and icon style both windows share |
| `SingleInstance.cs` | Mutex plus a broadcast that raises the copy already running |
| `StartWithWindows.cs` | The sign-in entry under the user's `Run` key, and what Task Manager says of it |
| `app.manifest` | PerMonitorV2 DPI awareness, long paths |
| `MainWindow.xaml(.cs)` | UI and view logic |
| `OptionsWindow.xaml(.cs)` | The options, bound straight to the main window’s own properties |
| `ProgramNotFoundWindow.xaml(.cs)` | Says a button's program is missing, and offers to locate its exe |
| `TitleBar.cs` | Caption colour and rounded corners, via DWM |
| `GitService.cs` | Runs and parses `git worktree list --porcelain` and `git status --porcelain=v2` |
| `TrayIcon.cs` | The notification-area icon, straight through `Shell_NotifyIcon` |
| `PopupPlacement.cs` | Puts the tray menu on the cursor and gives it the foreground |
| `LinkPaths.cs` | Rewrites git's paths back through the symbolic link you picked |
| `Launcher.cs` | Finds and opens VS Code / terminal / Explorer / Git Extensions / the Visual Studio script / Android Studio |
| `ExternalTool.cs` | A program a button opens: where it is, and whether its button is up |
| `AppIcons.cs` | The icons of the programs the buttons open, asked of the shell |
| `TopLevelWindows.cs` | A program's windows by title, and bringing one forward |
| `VsCodeWindows.cs` | Finds and focuses the VS Code window that has a worktree open |
| `GitExtensionsWindows.cs` | The same for Git Extensions |
| `AndroidStudioWindows.cs` | The same for Android Studio, from its titles and its list of open projects |
| `OpenMark.cs` | Marks a button whose program already has the worktree open |
| `Demo.cs` | The demo mode the README's pictures are taken in |
| `VisualStudioInstances.cs` | The same for Visual Studio, through the Running Object Table |
| `VisualStudioInstance.cs` | One instance: what it has open, and which of the two ways |
| `PullRequests.cs` | The pull requests of the worktrees' branches, open, merged or closed, with their checks and review |
| `GitHubToken.cs` | A GitHub token the machine already keeps, for pull requests and the update check |
| `Commands.cs` | Runs git and gh quietly, for the GitHub lookups |
| `UpdateService.cs` | Finds a newer GitHub release, and installs it over this copy |
| `MonitorWorkArea.cs` | Work area of the monitor the window is on, for the auto-size cap |
| `AppIcon.cs` | Picks the icon colourway that suits the theme, and builds the tray’s copy of it |
| `Settings.cs` | JSON settings in `%APPDATA%` |
| `WhatsNew.cs` | Reads the changelog compiled into the exe, for the first run of a new version |
| `SlotVisibility.cs` | Whether a row's button shows, holds its column open, or takes no room |
| `BoolToVisibilityConverter.cs` | The small converters the bindings use |
| `Worktree.cs` | One row: a worktree, and what its buttons and counts show |
| `tests\WorktreeHelper.Tests` | xunit cover for the parsers, the update service and its sign-in, the link rewriting, the options and button choices |

## License

[Apache 2.0](LICENSE).

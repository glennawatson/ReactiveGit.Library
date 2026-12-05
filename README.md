# ReactiveGit.Library

Runs git commands and returns the results as `IObservable<T>` sequences, for .NET 10 and .NET 11 on Linux, Windows and macOS. Read branches, commits, tags and reflogs, commit changes, check out, reset, rebase and squash. The packages support trimming and Native AOT.

The library runs the git command line you already have installed. It needs no native library and no bundled git.

## Install

```sh
dotnet add package ReactiveGITLibrary.GitProcess
```

- `ReactiveGITLibrary.GitProcess` runs git and holds the managers below.
- `ReactiveGITLibrary.Core` holds the models (`GitBranch`, `GitCommit`, `GitTag`, `GitRefLog`), the manager interfaces and the Rx helpers. Reference it on its own when you only need the contracts, for example in a view model project.

## Open a repository and read its history

Create one `GitProcessManager` for each repository and pass it to the managers you need. Each sequence is cold. Git runs when you subscribe, and runs again for each subscription.

```csharp
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;

using var git = new GitProcessManager("/path/to/repository");
using var branches = new BranchManager(git);

var current = await branches.CurrentBranch.FirstAsync().ToTask();
var commits = await branches.GetCommitsForBranch(current, skip: 0, limit: 50, GitLogOptions.None).ToList().ToTask();

foreach (var commit in commits)
{
    Console.WriteLine($"{commit.ShaShort} {commit.DateTime:yyyy-MM-dd} {commit.Author.Name}: {commit.MessageShort}");
}
```

`GitLogOptions` changes which commits come back:

- `TopologicalOrder` lists children before their parents.
- `IncludeMerges` keeps merge commits.
- `IncludeRemotes` adds commits reachable from remote branches.
- `BranchOnlyAndParent` follows the first parent and leaves out merges.

`commit.MessageLong` reads the full message when you subscribe to it. `GetCommitMessagesAfterParent` reads every message after a commit, which helps when you build a squash message.

## Branches

```csharp
var local = await branches.GetLocalBranches().ToList().ToTask();
var remote = await branches.GetRemoteBranches().ToList().ToTask();
var upstream = await branches.GetRemoteBranch(current).FirstOrDefaultAsync().ToTask();
var count = await branches.GetCommitCount(current).ToTask();
var dirty = await branches.IsWorkingDirectoryDirty().ToTask();
```

`CurrentBranch` first emits the branch that is checked out, then each branch that `CheckoutBranch` switches to. A detached HEAD is reported as `HEAD`. `GetRemoteBranch` completes without a value when the branch has no upstream.

```csharp
using var subscription = branches.CurrentBranch.Subscribe(branch => Console.WriteLine($"On {branch}"));
await branches.CheckoutBranch(new GitBranch("feature", isRemote: false, isCheckedOut: false), force: false).ToTask();
```

## Commit changes

`CommitManager` commits what is staged. The message goes to git on standard input, so it can hold any text. Pass `null` for the author or committer to use the repository's git configuration.

```csharp
using ReactiveGit.Library.Core.Model;

var commits = new CommitManager(git);
await git.RunGit(["add", "--all"]).ToTask();
await commits.Create("Add the report page\n\nThe page lists every open item.", new GitUserDetails("Ada", "ada@example.com"), null).ToTask();
```

## Tags and reflog

```csharp
var tags = new TagManager(git);
foreach (var tag in await tags.GetTags().ToList().ToTask())
{
    var message = string.Join('\n', await tag.Message.ToList().ToTask());
    Console.WriteLine($"{tag.Name} {tag.DateTime:yyyy-MM-dd} {message}");
}

var refLog = new RefLogManager(git);
foreach (var entry in await refLog.GetRefLog(current).ToList().ToTask())
{
    Console.WriteLine($"{entry.ShaShort} {entry.Action}: {entry.MessageShort}");
}
```

Annotated tags report the tagger date and lightweight tags report the commit date. Reflog entries report when the branch moved.

## Rebase and squash

Rebase and squash refuse to start when the working tree has uncommitted changes. Git never opens an editor: rebase keeps the prepared messages, and squash uses the message you pass.

```csharp
var rebase = new RebaseManager(git, branches);

try
{
    await rebase.Rebase(new GitBranch("main", isRemote: false, isCheckedOut: false)).ToTask();
}
catch (GitProcessException)
{
    // With conflicts, resolve and stage them, then call ContinueRebase, Skip or Abort.
    if (await rebase.HasConflicts().ToTask())
    {
        await rebase.Abort().ToTask();
    }
}

// Replace every commit after the oldest one shown with a single commit.
var history = await branches.GetCommitsForBranch(current, 0, 10, GitLogOptions.None).ToList().ToTask();
await rebase.Squash("Build the report page", history[^1]).ToTask();
```

`IsRebaseInProgress` works in linked worktrees and repositories with a separate git directory. `ContinueRebase` takes an optional message that is committed before the rebase continues.

## Reset and check out

```csharp
var objects = new GitObjectManager(git);
await objects.Reset(history[1], ResetMode.Hard).ToTask();
await objects.Checkout(history[2], force: false).ToTask();
```

`ResetMode` is `Soft`, `Mixed` or `Hard`, as for `git reset`.

## Create a repository

```csharp
var creator = new RepositoryCreator(path => new GitProcessManager(path));
await creator.CreateRepository("/path/to/new-repository").ToTask();
```

The directory must exist and be empty.

## Run your own git command

`RunGit` passes each argument to git as is, with no shell and no quoting rules to get wrong. It emits each line git writes to standard output.

```csharp
var options = GitRunOptions.Default with
{
    StandardInput = "hello\n",
    EnvironmentVariables = new Dictionary<string, string> { ["GIT_AUTHOR_DATE"] = "2026-01-01T00:00:00Z" },
};

var hash = await git.RunGit(["hash-object", "--stdin"], options).FirstAsync().ToTask();
```

- `GitRunOptions.Shown` copies the command and its output to `GitOutput`, for a log or console view.
- `IncludeStandardArguments` (on by default) turns off colour, paging and path quoting so output is plain text.
- `GitUpdated` emits after each command finishes, so a view can refresh.

Commands for one repository run one at a time, so they never compete for git's index lock. Git is started with `GIT_TERMINAL_PROMPT=0`, so it fails rather than waiting for a password nobody can type.

## Errors and cancellation

A command that exits with a non-zero code fails its sequence once with a `GitProcessException`. The exception holds the command in `CommandName`, the combined output in `ProcessOutput`, and `ExitCode`. On .NET 11 a git process ended by a signal is reported as that signal, not as an exit code.

Disposing a subscription, or cancelling the token passed to `ToTask`, kills the git process and its children.

```csharp
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var lines = await git.RunGit(["fetch", "--all"], GitRunOptions.Shown).ToList().ToTask(timeout.Token);
```

## Find git

`GitProcessManager` looks for git on `PATH`. On Windows it also checks the Git for Windows folders under Program Files and the per-user install. To use a particular git, pass its path:

```csharp
using var git = new GitProcessManager("/path/to/repository", "/opt/git/bin/git");
```

`GitExecutableLocator.FindGitExecutable()` returns the path it would use, or `null` when git is not installed.

## Helpers

- `AsyncMemoizingMRUCache<TKey, TValue>` keeps the most recent results of an asynchronous lookup, such as avatar downloads. Callers who ask for a key while it is loading share one task. A failed or cancelled lookup is dropped, so the next call tries again.
- `CompleteIfTrue` runs an operation only when a condition sequence first produces `true`. `WhenDone` turns any sequence into one `Unit` when it completes.
- `BinarySearchIndexOf` and `BinarySearchIndexOfBy` search a sorted `IReadOnlyList<T>` and return the complement of the insertion point when the item is missing.

```csharp
using ReactiveGit.Library.Core.ExtensionMethods;

var avatars = new AsyncMemoizingMRUCache<string, byte[]>(
    (email, _, token) => DownloadAvatarAsync(email, token),
    maxSize: 100);

var image = await avatars.GetAsync("ada@example.com", null, CancellationToken.None);

await branches.IsWorkingDirectoryDirty()
    .Select(dirty => !dirty)
    .CompleteIfTrue(rebase.Rebase(new GitBranch("main", isRemote: false, isCheckedOut: false)))
    .ToTask();
```

## Build and test

Use the .NET 11 SDK with the .NET 10 runtime to build and test both target frameworks. The tests create temporary repositories, so git must be installed.

```sh
cd src
dotnet build ReactiveGit.Library.slnx -c Release
dotnet test --project tests/ReactiveGit.Library.Tests/ReactiveGit.Library.Tests.csproj -c Release
```

To report a bug, request a feature or submit a pull request, see the [contributor guide](CONTRIBUTING.md).

## Licence

ReactiveGit.Library is [MIT licensed](https://github.com/glennawatson/ReactiveGit.Library/blob/master/LICENSE).

See [GitHub releases](https://github.com/glennawatson/ReactiveGit.Library/releases) for version notes, source commits and NuGet downloads.

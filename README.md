# ReactiveGit.Library

Runs git commands and returns the results as `IObservable<T>` sequences, for .NET 10 and .NET 11 on Linux, Windows and macOS. It covers what a desktop git client needs: status, staging, diffs, commits, branches, tags, stashes, remotes, merges, rebases, file history and blame. The packages support trimming and Native AOT.

The library runs the git command line you already have installed. It needs no native library and no bundled git. Its sequences are built with [ReactiveUI.Primitives](https://github.com/reactiveui/Primitives).

## Install

```sh
dotnet add package ReactiveGITLibrary.GitProcess
```

- `ReactiveGITLibrary.GitProcess` runs git and holds the managers below.
- `ReactiveGITLibrary.Core` holds the models, such as `GitBranch`, `GitCommit` and `GitFileStatus`, the manager interfaces and the sequence helpers. Reference it on its own when you only need the contracts, for example in a view model project.

## Open a repository and read its history

Create one `GitProcessManager` for each repository and pass it to the managers you need. Each sequence is cold. Git runs when you subscribe, and runs again for each subscription.

The examples await sequences with the ReactiveUI.Primitives task helpers. `FirstAsync` and `LastAsync` return a task for the first or last value, and `CollectList` gathers every value into one list.

```csharp
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

using var git = new GitProcessManager("/path/to/repository");
using var branches = new BranchManager(git);

var current = await branches.CurrentBranch.FirstAsync(token);
var commits = await branches.GetCommitsForBranch(current, skip: 0, limit: 50, GitLogOptions.None).CollectList().LastAsync(token);

foreach (var commit in commits)
{
    Console.WriteLine($"{commit.ShaShort} {commit.DateTime:yyyy-MM-dd} {commit.Author.Name}: {commit.MessageShort}");
}
```

`GitLogOptions` changes which commits come back:

- `TopologicalOrder` lists children before their parents.
- `IncludeMerges` keeps merge commits.
- `IncludeRemotes` adds commits reachable from remote branches.
- `AllReferences` lists every branch, remote branch and tag, as a full commit graph shows.
- `BranchOnlyAndParent` follows the first parent and leaves out merges.

Each commit lists its parent SHAs in `Parents` and the names that point at it in `References`, such as `HEAD -> main`, `origin/main` and `tag: v1.0`. A graph view needs both. `commit.MessageLong` reads the full message when you subscribe to it.

## Working copy

`WorkingCopyManager` reads the state of each changed file, stages and unstages files, and discards changes.

```csharp
var workingCopy = new WorkingCopyManager(git);

foreach (var file in await workingCopy.GetStatus().CollectList().LastAsync(token))
{
    Console.WriteLine($"{file.StagedState,-10} {file.UnstagedState,-10} {file.Path}");
}

await workingCopy.Stage(["src/Report.cs"]).LastAsync(token);
await workingCopy.Unstage(["README.md"]).LastAsync(token);
await workingCopy.Discard(["scratch.txt"]).LastAsync(token);
```

- `GitFileStatus` gives the staged and unstaged state of a file, and the original path of a rename.
- `IsStaged`, `IsUnstaged` and `IsConflicted` say which lists a file belongs in.
- `Discard` restores tracked files and deletes untracked ones.
- `Unstage` also works before the first commit.

### Diffs and partial staging

`GetDiff` returns the unified diff of one file, staged or unstaged. An untracked file shows as all new lines.

`ApplyPatch` applies part of a diff. Pass a patch with the file header and the hunks you want. Apply it to the staging area to stage those hunks. Add `reverse: true` to unstage them. Apply it in reverse to the working tree to discard them.

```csharp
var diff = await workingCopy.GetDiff("src/Report.cs", staged: false).CollectList().LastAsync(token);
var patch = BuildPatchForOneHunk(diff);
await workingCopy.ApplyPatch(patch, PatchTarget.StagingArea, reverse: false).LastAsync(token);
```

## Commit changes

`CommitManager` commits what is staged. The message goes to git on standard input, so it can hold any text. Pass `null` for the author or committer to use the repository's git configuration.

```csharp
var commits = new CommitManager(git);
await commits.Create("Add the report page\n\nThe page lists every open item.", new GitUserDetails("Ada", "ada@example.com"), null).LastAsync(token);

// Replace the last commit with the staged changes and a new message.
var previous = await commits.GetLastMessage().FirstAsync(token);
await commits.Amend($"{previous}\n\nAlso fixes the footer.").LastAsync(token);
```

## Branches

```csharp
var local = await branches.GetLocalBranches().CollectList().LastAsync(token);
var remote = await branches.GetRemoteBranches().CollectList().LastAsync(token);
var dirty = await branches.IsWorkingDirectoryDirty().LastAsync(token);

await branches.CreateBranch("feature/report", startPoint: null, checkout: true).LastAsync(token);
await branches.RenameBranch(new GitBranch("feature/report", false, true), "feature/reports").LastAsync(token);
await branches.DeleteBranch(new GitBranch("old-work", false, false), force: false).LastAsync(token);
```

`CurrentBranch` first emits the branch that is checked out, then each branch that this manager switches to. A detached HEAD is reported as `HEAD`.

## Remotes

`RemoteManager` fetches, pulls and pushes. Git never waits for a password: a remote that needs one fails instead, so set up a credential helper or SSH key first.

```csharp
var remotes = new RemoteManager(git);

await remotes.Fetch(remote: null, prune: true).LastAsync(token);
await remotes.Pull(rebase: true).LastAsync(token);
await remotes.Push(current, "origin", setUpstream: true, forceWithLease: false).LastAsync(token);

var tracking = await remotes.GetTrackingStatus(current).LastAsync(token);
Console.WriteLine($"{tracking.Upstream}: {tracking.Ahead} ahead, {tracking.Behind} behind");
```

`GetRemotes`, `AddRemote` and `RemoveRemote` manage the remote list. `PushTag` uploads one tag. `forceWithLease` replaces the remote branch only if nobody else pushed to it since your last fetch.

## Stashes

```csharp
var stashes = new StashManager(git);
await stashes.Save("half-done report", includeUntracked: true).LastAsync(token);

var latest = await stashes.GetStashes().FirstAsync(token);
await stashes.Pop(latest).LastAsync(token);
```

`Apply` keeps the stash. `Pop` applies it and deletes it. `Drop` deletes it without applying it.

## Merge, cherry-pick and revert

`MergeManager` never opens an editor. A merge that stops on conflicts fails its sequence with a `GitProcessException`. Resolve and stage the files, then commit, or call `AbortMerge`.

```csharp
var merges = new MergeManager(git);

await merges.Merge(new GitBranch("feature/report", false, false), noFastForward: true).LastAsync(token);
await merges.CherryPick(commits[3]).LastAsync(token);
await merges.Revert(commits[0]).LastAsync(token);
```

## History and blame

`HistoryManager` reads what a commit changed, the history of one file, and who last changed each line. A merge commit is compared with its first parent.

```csharp
var history = new HistoryManager(git, branches);

var files = await history.GetChangedFiles(commits[0]).CollectList().LastAsync(token);
var diff = await history.GetCommitDiff(commits[0], files[0].Path).CollectList().LastAsync(token);
var fileHistory = await history.GetFileHistory("src/Report.cs", limit: 100).CollectList().LastAsync(token);

foreach (var line in await history.Blame("src/Report.cs", revision: null).CollectList().LastAsync(token))
{
    Console.WriteLine($"{line.ShaShort} {line.Author,-12} {line.LineNumber,4} {line.Content}");
}
```

`GetFileHistory` follows a file across renames.

## Tags and reflog

```csharp
var tags = new TagManager(git);
await tags.CreateTag("v1.2.0", target: null, message: "Release 1.2.0").LastAsync(token);

foreach (var tag in await tags.GetTags().CollectList().LastAsync(token))
{
    Console.WriteLine($"{tag.Name} {tag.DateTime:yyyy-MM-dd} {await tag.Message.LastAsync(token)}");
}

var refLog = new RefLogManager(git);
foreach (var entry in await refLog.GetRefLog(current).CollectList().LastAsync(token))
{
    Console.WriteLine($"{entry.ShaShort} {entry.Action}: {entry.MessageShort}");
}
```

A tag with a message is an annotated tag. Pass `null` for a lightweight tag. Annotated tags report the tagger date and lightweight tags report the commit date.

## Rebase and squash

Rebase and squash refuse to start when the working tree has uncommitted changes. Git never opens an editor: rebase keeps the prepared messages, and squash uses the message you pass.

```csharp
var rebase = new RebaseManager(git, branches);

try
{
    await rebase.Rebase(new GitBranch("main", isRemote: false, isCheckedOut: false)).LastAsync(token);
}
catch (GitProcessException)
{
    // With conflicts, resolve and stage them, then call ContinueRebase, Skip or Abort.
    if (await rebase.HasConflicts().LastAsync(token))
    {
        await rebase.Abort().LastAsync(token);
    }
}

// Replace every commit after the oldest one shown with a single commit.
var recent = await branches.GetCommitsForBranch(current, 0, 10, GitLogOptions.None).CollectList().LastAsync(token);
await rebase.Squash("Build the report page", recent[^1]).LastAsync(token);
```

## Reset and check out

```csharp
var objects = new GitObjectManager(git);
await objects.Reset(recent[1], ResetMode.Hard).LastAsync(token);
await objects.Checkout(recent[2], force: false).LastAsync(token);
```

`ResetMode` is `Soft`, `Mixed` or `Hard`, as for `git reset`.

## Create a repository

```csharp
var creator = new RepositoryCreator(path => new GitProcessManager(path));
await creator.CreateRepository("/path/to/new-repository").LastAsync(token);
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

var hash = await git.RunGit(["hash-object", "--stdin"], options).FirstAsync(token);
```

- `GitRunOptions.Shown` marks a command the user asked for. It copies the command and its output to `GitOutput`, for a log or console view, and sets `ChangesRepository`.
- `GitUpdated` emits after each command with `ChangesRepository` set, before the command's own sequence completes. Reads do not trigger it, so a view can reload on `GitUpdated` without reloading after its own reads.
- `IncludeStandardArguments` (on by default) turns off colour, paging and path quoting so output is plain text.

Commands for one repository run one at a time, so they never compete for git's index lock. Git is started with `GIT_TERMINAL_PROMPT=0`, so it fails rather than waiting for a password nobody can type.

## Errors and cancellation

A command that exits with a non-zero code fails its sequence once with a `GitProcessException`. The exception holds the command in `CommandName`, the combined output in `ProcessOutput`, and `ExitCode`. On .NET 11 a git process ended by a signal is reported as that signal, not as an exit code.

Disposing a subscription, or cancelling the token passed to `FirstAsync` or `LastAsync`, kills the git process and its children.

```csharp
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var lines = await git.RunGit(["fetch", "--all"], GitRunOptions.Shown).CollectList().LastAsync(timeout.Token);
```

## Find git

`GitProcessManager` looks for git on `PATH`. On Windows it also checks the Git for Windows folders under Program Files and the per-user install. To use a particular git, pass its path:

```csharp
using var git = new GitProcessManager("/path/to/repository", "/opt/git/bin/git");
```

`GitExecutableLocator.FindGitExecutable()` returns the path it would use, or `null` when git is not installed.

## Helpers

- `AsyncMemoizingMRUCache<TKey, TValue>` keeps the most recent results of an asynchronous lookup, such as avatar downloads. Callers who ask for a key while it is loading share one task. A failed or cancelled lookup is dropped, so the next call tries again.
- `CompleteIfTrue` runs an operation only when a condition sequence first produces `true`. `WhenDone` turns any sequence into one `RxVoid` when it completes.
- `BinarySearchIndexOf` and `BinarySearchIndexOfBy` search a sorted `IReadOnlyList<T>` and return the complement of the insertion point when the item is missing.

```csharp
using ReactiveGit.Library.Core.ExtensionMethods;

var avatars = new AsyncMemoizingMRUCache<string, byte[]>(
    (email, _, token) => DownloadAvatarAsync(email, token),
    maxSize: 100);

var image = await avatars.GetAsync("ada@example.com", null, CancellationToken.None);

await branches.IsWorkingDirectoryDirty()
    .Map(dirty => !dirty)
    .CompleteIfTrue(rebase.Rebase(new GitBranch("main", isRemote: false, isCheckedOut: false)))
    .LastAsync(token);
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

ReactiveGit.Library is [MIT licensed](https://github.com/glennawatson/ReactiveGit.Library/blob/main/LICENSE).

See [GitHub releases](https://github.com/glennawatson/ReactiveGit.Library/releases) for version notes, source commits and NuGet downloads.

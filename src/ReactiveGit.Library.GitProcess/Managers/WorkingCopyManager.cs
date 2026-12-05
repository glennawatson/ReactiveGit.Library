// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Helpers;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Reads and changes the working tree and the staging area by running git.</summary>
[System.Diagnostics.DebuggerDisplay("WorkingCopyManager: {_gitProcessManager}")]
public sealed class WorkingCopyManager : IWorkingCopyManager
{
    /// <summary>The exit code <c>git diff --no-index</c> uses to say the files differ, which is not a failure.</summary>
    private const int DiffFoundExitCode = 1;

    /// <summary>Ends the options so a path that starts with a dash is not read as an option.</summary>
    private const string EndOfOptions = "--";

    /// <summary>Stops <c>git status</c> refreshing the index, so a status read never writes to the repository or wakes a file watcher.</summary>
    private const string NoOptionalLocks = "--no-optional-locks";

    /// <summary>The option that points a command at the staging area.</summary>
    private const string CachedOption = "--cached";

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="WorkingCopyManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public WorkingCopyManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<GitFileStatus> GetStatus() =>
        _gitProcessManager.RunGit([NoOptionalLocks, "status", "--porcelain=v2", "--untracked-files=all", "--ignore-submodules=dirty"])
            .Map(PorcelainStatusParser.Parse)
            .Keep(static status => status is not null)
            .Map(static status => status!);

    /// <inheritdoc/>
    public IObservable<RxVoid> Stage(IEnumerable<string> paths)
    {
        var list = ToPathList(paths);
        return list.Count == 0
            ? Signal.Emit(RxVoid.Default)
            : _gitProcessManager.RunGit(["add", "--all", EndOfOptions, .. list], GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> StageAll() =>
        _gitProcessManager.RunGit(["add", "--all"], GitRunOptions.Shown).WhenDone();

    /// <inheritdoc/>
    public IObservable<RxVoid> Unstage(IEnumerable<string> paths)
    {
        var list = ToPathList(paths);
        if (list.Count == 0)
        {
            return Signal.Emit(RxVoid.Default);
        }

        // restore --staged needs a commit to restore from, so an unborn branch removes the paths from the index instead.
        return HasHead()
            .FlatMap(hasHead => _gitProcessManager.RunGit(
                hasHead ? ["restore", "--staged", EndOfOptions, .. list] : ["rm", CachedOption, "--quiet", "-r", EndOfOptions, .. list],
                GitRunOptions.Shown))
            .WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Discard(IEnumerable<string> paths)
    {
        var list = ToPathList(paths);
        if (list.Count == 0)
        {
            return Signal.Emit(RxVoid.Default);
        }

        return GetStatus()
            .Keep(static status => status.UnstagedState == GitFileState.Untracked)
            .Map(static status => status.Path)
            .CollectList()
            .FlatMap(untrackedInRepository =>
            {
                var (tracked, untracked) = SplitByTracking(list, untrackedInRepository);
                var restore = tracked.Count == 0
                    ? Signal.Emit(RxVoid.Default)
                    : _gitProcessManager.RunGit(["restore", "--worktree", EndOfOptions, .. tracked], GitRunOptions.Shown).WhenDone();

                // clean only removes untracked files, so it cannot touch anything git still tracks.
                var clean = untracked.Count == 0
                    ? Signal.Emit(RxVoid.Default)
                    : _gitProcessManager.RunGit(["clean", "--force", EndOfOptions, .. untracked], GitRunOptions.Shown).WhenDone();
                return restore.IgnoreValues().Chain(clean);
            });
    }

    /// <inheritdoc/>
    public IObservable<string> GetDiff(string path, bool staged)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (staged)
        {
            return _gitProcessManager.RunGit(["diff", CachedOption, "--find-renames", EndOfOptions, path]);
        }

        // An untracked file has no staged version to compare with, so it is compared with an empty file. diff
        // --no-index exits with 1 when the files differ, which here is the expected result.
        return IsUntracked(path).FlatMap(untracked => untracked
            ? _gitProcessManager.RunGit(["diff", "--no-index", EndOfOptions, "/dev/null", path])
                .Recover<string, GitProcessException>(static error => error.ExitCode == DiffFoundExitCode ? Signal.None<string>() : Signal.Fail<string>(error))
            : _gitProcessManager.RunGit(["diff", EndOfOptions, path]));
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> ApplyPatch(string patch, PatchTarget target, bool reverse)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patch);

        List<string> arguments = ["apply", "--whitespace=nowarn"];
        if (target == PatchTarget.StagingArea)
        {
            arguments.Add(CachedOption);
        }

        if (reverse)
        {
            arguments.Add("--reverse");
        }

        arguments.Add("-");

        // git apply rejects a patch that does not end with a newline.
        var text = patch.EndsWith('\n') ? patch : $"{patch}\n";
        return _gitProcessManager.RunGit(arguments, GitRunOptions.Shown with { StandardInput = text }).WhenDone();
    }

    /// <summary>Copies and checks a path list.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The paths, without blanks.</returns>
    private static List<string> ToPathList(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        List<string> list = [];
        foreach (var path in paths)
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                list.Add(path);
            }
        }

        return list;
    }

    /// <summary>Splits paths into the ones git tracks and the ones it does not.</summary>
    /// <param name="paths">The paths to split.</param>
    /// <param name="untrackedInRepository">Every untracked path in the repository.</param>
    /// <returns>The tracked and the untracked paths.</returns>
    private static (List<string> Tracked, List<string> Untracked) SplitByTracking(List<string> paths, IList<string> untrackedInRepository)
    {
        var untrackedSet = new HashSet<string>(untrackedInRepository, StringComparer.Ordinal);
        List<string> tracked = [];
        List<string> untracked = [];
        foreach (var path in paths)
        {
            (untrackedSet.Contains(path) ? untracked : tracked).Add(path);
        }

        return (tracked, untracked);
    }

    /// <summary>Reads whether the current branch has a commit.</summary>
    /// <returns>A sequence that emits once.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IObservable<bool> HasHead() =>
        _gitProcessManager.RunGit(["rev-parse", "--verify", "--quiet", "HEAD"])
            .Any()
            .Recover<bool, GitProcessException>(static _ => Signal.Emit(false));

    /// <summary>Reads whether git does not track a path.</summary>
    /// <param name="path">The path relative to the working tree.</param>
    /// <returns>A sequence that emits once.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IObservable<bool> IsUntracked(string path) =>
        _gitProcessManager.RunGit(["ls-files", "--others", "--exclude-standard", EndOfOptions, path]).Any();
}

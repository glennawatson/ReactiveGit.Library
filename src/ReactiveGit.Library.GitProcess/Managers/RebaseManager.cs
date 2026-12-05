// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Rebases and squashes branches by running git.</summary>
[System.Diagnostics.DebuggerDisplay("RebaseManager: {_branchManager}")]
public sealed class RebaseManager : IRebaseManager
{
    /// <summary>The git sub-command these operations run.</summary>
    private const string RebaseCommand = "rebase";

    /// <summary>
    /// Options that stop git opening an editor. git runs the editor through its shell, and <c>true</c> accepts the
    /// prepared message as is.
    /// </summary>
    private static readonly GitRunOptions NonInteractiveEditor = GitRunOptions.Shown with
    {
        EnvironmentVariables = new Dictionary<string, string>(StringComparer.Ordinal) { ["GIT_EDITOR"] = "true", ["GIT_SEQUENCE_EDITOR"] = "true", },
    };

    /// <summary>The branch manager used to check the working tree.</summary>
    private readonly IBranchManager _branchManager;

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcess;

    /// <summary>Initializes a new instance of the <see cref="RebaseManager"/> class.</summary>
    /// <param name="processManager">The process manager that runs git.</param>
    /// <param name="branchManager">The branch manager used to check the working tree.</param>
    public RebaseManager(IGitProcessManager processManager, IBranchManager branchManager)
    {
        ArgumentNullException.ThrowIfNull(processManager);
        ArgumentNullException.ThrowIfNull(branchManager);
        _gitProcess = processManager;
        _branchManager = branchManager;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> Abort() =>
        _gitProcess.RunGit([RebaseCommand, "--abort"], GitRunOptions.Shown).WhenDone();

    /// <inheritdoc/>
    public IObservable<RxVoid> ContinueRebase(string? commitMessage)
    {
        var continueRebase = _gitProcess.RunGit([RebaseCommand, "--continue"], NonInteractiveEditor).WhenDone();
        return string.IsNullOrWhiteSpace(commitMessage)
            ? continueRebase
            : _gitProcess.RunGit(["commit", "--file=-"], GitRunOptions.Shown with { StandardInput = commitMessage })
            .IgnoreValues()
            .Map(static _ => RxVoid.Default)
            .Chain(continueRebase);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<bool> HasConflicts() => _branchManager.IsMergeConflict();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<bool> IsRebaseInProgress() =>
        // --git-path resolves the rebase state folders for worktrees and custom git directories too.
        _gitProcess.RunGit(["rev-parse", "--git-path", "rebase-merge", "--git-path", "rebase-apply"])
            .Any(path => Directory.Exists(Path.Combine(_gitProcess.RepositoryPath, path)));

    /// <inheritdoc/>
    public IObservable<RxVoid> Rebase(GitBranch parentBranch)
    {
        ArgumentNullException.ThrowIfNull(parentBranch);

        return WhenWorkingTreeClean(
            _gitProcess.RunGit([RebaseCommand, parentBranch.FriendlyName], NonInteractiveEditor).WhenDone());
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> Skip() =>
        _gitProcess.RunGit([RebaseCommand, "--skip"], NonInteractiveEditor).WhenDone();

    /// <inheritdoc/>
    public IObservable<RxVoid> Squash(string newCommitMessage, GitCommit startCommit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newCommitMessage);
        ArgumentNullException.ThrowIfNull(startCommit);

        // A soft reset keeps every change after the start commit staged, so one commit replaces them all.
        var squash = _gitProcess.RunGit(["reset", "--soft", startCommit.Sha], GitRunOptions.Shown)
            .IgnoreValues()
            .Map(static _ => RxVoid.Default)
            .Chain(_gitProcess.RunGit(["commit", "--file=-"], GitRunOptions.Shown with { StandardInput = newCommitMessage }).WhenDone());

        return WhenWorkingTreeClean(squash);
    }

    /// <summary>Runs an operation only when the working tree has no uncommitted changes.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The operation, or a failure when the working tree is dirty.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IObservable<RxVoid> WhenWorkingTreeClean(IObservable<RxVoid> operation) =>
        _branchManager.IsWorkingDirectoryDirty()
            .FlatMap(isDirty => isDirty
                ? Signal.Fail<RxVoid>(new GitProcessException("The working directory has uncommitted changes."))
                : operation);
}

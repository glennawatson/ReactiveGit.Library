// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Merges, cherry-picks and reverts by running git.</summary>
[System.Diagnostics.DebuggerDisplay("MergeManager: {_gitProcessManager}")]
public sealed class MergeManager : IMergeManager
{
    /// <summary>Options that stop git waiting on a commit message editor that nobody can see.</summary>
    private static readonly GitRunOptions NoEditor = GitRunOptions.Shown with
    {
        EnvironmentVariables = new Dictionary<string, string>(StringComparer.Ordinal) { ["GIT_EDITOR"] = "true" },
    };

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="MergeManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public MergeManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Merge(GitBranch branch, bool noFastForward)
    {
        ArgumentNullException.ThrowIfNull(branch);

        return _gitProcessManager.RunGit(["merge", "--no-edit", noFastForward ? "--no-ff" : "--ff", branch.FriendlyName], NoEditor).WhenDone();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> AbortMerge() =>
        _gitProcessManager.RunGit(["merge", "--abort"], GitRunOptions.Shown).WhenDone();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<bool> IsMergeInProgress()
    {
        // --git-path resolves MERGE_HEAD inside worktrees and custom git directories too.
        return _gitProcessManager.RunGit(["rev-parse", "--git-path", "MERGE_HEAD"])
            .Take(1)
            .Map(path => File.Exists(Path.Combine(_gitProcessManager.RepositoryPath, path)));
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> CherryPick(IGitIdObject commit)
    {
        ArgumentNullException.ThrowIfNull(commit);

        return _gitProcessManager.RunGit(["cherry-pick", commit.Sha], NoEditor).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Revert(IGitIdObject commit)
    {
        ArgumentNullException.ThrowIfNull(commit);

        return _gitProcessManager.RunGit(["revert", "--no-edit", commit.Sha], NoEditor).WhenDone();
    }
}

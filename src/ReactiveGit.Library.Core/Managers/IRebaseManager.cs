// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Rebases and squashes branches.</summary>
public interface IRebaseManager
{
    /// <summary>Aborts the rebase in progress.</summary>
    /// <returns>A sequence that emits once when the rebase is aborted.</returns>
    IObservable<RxVoid> Abort();

    /// <summary>Continues the rebase in progress after conflicts are resolved and staged.</summary>
    /// <param name="commitMessage">The message for the resolved commit, or <see langword="null"/> to keep the original message.</param>
    /// <returns>A sequence that emits once when git continues the rebase.</returns>
    IObservable<RxVoid> ContinueRebase(string? commitMessage);

    /// <summary>Checks whether the index has unmerged entries.</summary>
    /// <returns>A sequence that emits <see langword="true"/> when there are conflicts.</returns>
    IObservable<bool> HasConflicts();

    /// <summary>Checks whether a rebase is in progress.</summary>
    /// <returns>A sequence that emits <see langword="true"/> when a rebase is in progress.</returns>
    IObservable<bool> IsRebaseInProgress();

    /// <summary>Rebases the current branch onto another branch.</summary>
    /// <param name="parentBranch">The branch to rebase onto.</param>
    /// <returns>A sequence that emits once when the rebase completes, or fails when it stops on a conflict.</returns>
    IObservable<RxVoid> Rebase(GitBranch parentBranch);

    /// <summary>Skips the current commit of the rebase in progress.</summary>
    /// <returns>A sequence that emits once when git moves to the next commit.</returns>
    IObservable<RxVoid> Skip();

    /// <summary>Squashes every commit after a start commit into one new commit.</summary>
    /// <param name="newCommitMessage">The message for the squashed commit.</param>
    /// <param name="startCommit">The commit to squash onto, which is kept.</param>
    /// <returns>A sequence that emits once when the squashed commit is created.</returns>
    IObservable<RxVoid> Squash(string newCommitMessage, GitCommit startCommit);
}

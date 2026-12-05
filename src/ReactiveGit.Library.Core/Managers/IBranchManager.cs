// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Reads and changes branches and their history.</summary>
public interface IBranchManager : IDisposable
{
    /// <summary>
    /// Gets a sequence that emits the checked-out branch when subscribed to, and again after each checkout through this manager.
    /// </summary>
    IObservable<GitBranch> CurrentBranch { get; }

    /// <summary>Checks out a branch.</summary>
    /// <param name="branch">The branch to check out.</param>
    /// <param name="force">Whether to discard local changes that would block the checkout.</param>
    /// <returns>A sequence that emits once when the checkout completes.</returns>
    IObservable<RxVoid> CheckoutBranch(GitBranch branch, bool force);

    /// <summary>Counts the commits reachable from a branch.</summary>
    /// <param name="branchName">The branch.</param>
    /// <returns>A sequence that emits the count.</returns>
    IObservable<int> GetCommitCount(GitBranch branchName);

    /// <summary>Reads the full message of a commit.</summary>
    /// <param name="commit">The commit.</param>
    /// <returns>A sequence that emits the message.</returns>
    IObservable<string> GetCommitMessageLong(GitCommit commit);

    /// <summary>Reads the full messages of the commits after a parent commit up to <c>HEAD</c>, newest first.</summary>
    /// <param name="parent">The parent commit, which is not included.</param>
    /// <returns>A sequence that emits each message.</returns>
    IObservable<string> GetCommitMessagesAfterParent(GitCommit parent);

    /// <summary>Reads the commits of a branch, newest first.</summary>
    /// <param name="branch">The branch, or <see langword="null"/> for <c>HEAD</c>.</param>
    /// <param name="skip">The number of commits to skip.</param>
    /// <param name="limit">The most commits to return, or 0 for no limit.</param>
    /// <param name="logOptions">Options that change which commits are returned.</param>
    /// <returns>A sequence that emits each commit.</returns>
    IObservable<GitCommit> GetCommitsForBranch(GitBranch? branch, int skip, int limit, GitLogOptions logOptions);

    /// <summary>Reads the local and remote-tracking branches.</summary>
    /// <returns>A sequence that emits each branch.</returns>
    IObservable<GitBranch> GetLocalAndRemoteBranches();

    /// <summary>Reads the local branches.</summary>
    /// <returns>A sequence that emits each branch.</returns>
    IObservable<GitBranch> GetLocalBranches();

    /// <summary>Reads the upstream branch a local branch tracks.</summary>
    /// <param name="branch">The local branch.</param>
    /// <returns>A sequence that emits the upstream branch, or completes empty when the branch has no upstream.</returns>
    IObservable<GitBranch> GetRemoteBranch(GitBranch branch);

    /// <summary>Reads the remote-tracking branches.</summary>
    /// <returns>A sequence that emits each branch.</returns>
    IObservable<GitBranch> GetRemoteBranches();

    /// <summary>Checks whether the index has unmerged entries.</summary>
    /// <returns>A sequence that emits <see langword="true"/> when there is a merge conflict.</returns>
    IObservable<bool> IsMergeConflict();

    /// <summary>Checks whether the working tree has uncommitted or untracked changes.</summary>
    /// <returns>A sequence that emits <see langword="true"/> when the working tree is dirty.</returns>
    IObservable<bool> IsWorkingDirectoryDirty();

    /// <summary>Creates a local branch.</summary>
    /// <param name="name">The new branch name.</param>
    /// <param name="startPoint">The commit the branch starts at, or <see langword="null"/> for the current commit.</param>
    /// <param name="checkout"><see langword="true"/> to check out the new branch.</param>
    /// <returns>A sequence that emits once when the branch is created.</returns>
    IObservable<RxVoid> CreateBranch(string name, IGitIdObject? startPoint, bool checkout);

    /// <summary>Deletes a local branch.</summary>
    /// <param name="branch">The branch.</param>
    /// <param name="force"><see langword="true"/> to delete the branch even when its commits are not merged anywhere else.</param>
    /// <returns>A sequence that emits once when the branch is deleted.</returns>
    IObservable<RxVoid> DeleteBranch(GitBranch branch, bool force);

    /// <summary>Renames a local branch.</summary>
    /// <param name="branch">The branch.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>A sequence that emits once when the branch is renamed.</returns>
    IObservable<RxVoid> RenameBranch(GitBranch branch, string newName);
}

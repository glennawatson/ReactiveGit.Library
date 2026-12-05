// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Brings commits from other branches into the current branch.</summary>
public interface IMergeManager
{
    /// <summary>Merges a branch into the current branch.</summary>
    /// <param name="branch">The branch to merge.</param>
    /// <param name="noFastForward"><see langword="true"/> to always create a merge commit, even when git could move the branch forward instead.</param>
    /// <returns>A sequence that emits once when the merge finishes. It fails when the merge stops on conflicts.</returns>
    IObservable<RxVoid> Merge(GitBranch branch, bool noFastForward);

    /// <summary>Stops a merge that stopped on conflicts and puts the branch back as it was.</summary>
    /// <returns>A sequence that emits once when the merge is abandoned.</returns>
    IObservable<RxVoid> AbortMerge();

    /// <summary>Reads whether a merge is waiting for its conflicts to be resolved.</summary>
    /// <returns>A sequence that emits once.</returns>
    IObservable<bool> IsMergeInProgress();

    /// <summary>Copies the changes of a commit onto the current branch as a new commit.</summary>
    /// <param name="commit">The commit to copy.</param>
    /// <returns>A sequence that emits once when the new commit is made. It fails when the copy stops on conflicts.</returns>
    IObservable<RxVoid> CherryPick(IGitIdObject commit);

    /// <summary>Makes a new commit that undoes the changes of a commit.</summary>
    /// <param name="commit">The commit to undo.</param>
    /// <returns>A sequence that emits once when the new commit is made. It fails when the undo stops on conflicts.</returns>
    IObservable<RxVoid> Revert(IGitIdObject commit);
}

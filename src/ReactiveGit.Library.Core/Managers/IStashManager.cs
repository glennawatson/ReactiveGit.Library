// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Saves changes away from the working copy and brings them back.</summary>
public interface IStashManager
{
    /// <summary>Reads every stash, newest first.</summary>
    /// <returns>A sequence that emits each stash.</returns>
    IObservable<GitStash> GetStashes();

    /// <summary>Saves the staged and unstaged changes in a new stash and cleans the working copy.</summary>
    /// <param name="message">The stash message, or <see langword="null"/> for git's default message.</param>
    /// <param name="includeUntracked"><see langword="true"/> to stash untracked files too.</param>
    /// <returns>A sequence that emits once when the stash is saved.</returns>
    IObservable<RxVoid> Save(string? message, bool includeUntracked);

    /// <summary>Applies a stash to the working copy and keeps the stash.</summary>
    /// <param name="stash">The stash.</param>
    /// <returns>A sequence that emits once when the stash is applied.</returns>
    IObservable<RxVoid> Apply(GitStash stash);

    /// <summary>Applies a stash to the working copy and deletes the stash.</summary>
    /// <param name="stash">The stash.</param>
    /// <returns>A sequence that emits once when the stash is applied and deleted.</returns>
    IObservable<RxVoid> Pop(GitStash stash);

    /// <summary>Deletes a stash without applying it.</summary>
    /// <param name="stash">The stash.</param>
    /// <returns>A sequence that emits once when the stash is deleted.</returns>
    IObservable<RxVoid> Drop(GitStash stash);
}

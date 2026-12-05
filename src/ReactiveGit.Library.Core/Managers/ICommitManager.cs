// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Creates commits.</summary>
public interface ICommitManager
{
    /// <summary>Commits the staged changes.</summary>
    /// <param name="message">The commit message.</param>
    /// <param name="author">The author, or <see langword="null"/> to use git's configured user.</param>
    /// <param name="committer">The committer, or <see langword="null"/> to use git's configured user.</param>
    /// <returns>A sequence that emits once when the commit is created.</returns>
    IObservable<RxVoid> Create(string message, GitUserDetails? author, GitUserDetails? committer);

    /// <summary>Replaces the last commit with one that holds its changes plus the staged changes, under a new message.</summary>
    /// <param name="message">The new commit message.</param>
    /// <returns>A sequence that emits once when the commit is replaced.</returns>
    IObservable<RxVoid> Amend(string message);

    /// <summary>Reads the full message of the last commit, for example to start an amend from.</summary>
    /// <returns>A sequence that emits the message once, or completes without a value when there are no commits.</returns>
    IObservable<string> GetLastMessage();
}

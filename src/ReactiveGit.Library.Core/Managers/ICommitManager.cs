// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive;
using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Creates commits.</summary>
public interface ICommitManager
{
    /// <summary>Commits the staged changes.</summary>
    /// <param name="message">The commit message.</param>
    /// <param name="author">The author, or <see langword="null"/> to use git's configured user.</param>
    /// <param name="committer">The committer, or <see langword="null"/> to use git's configured user.</param>
    /// <returns>A sequence that emits once when the commit is created.</returns>
    IObservable<Unit> Create(string message, GitUserDetails? author, GitUserDetails? committer);
}

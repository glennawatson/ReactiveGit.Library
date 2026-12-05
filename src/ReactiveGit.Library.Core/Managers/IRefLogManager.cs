// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Reads reflogs.</summary>
public interface IRefLogManager
{
    /// <summary>Reads the reflog of a branch, newest first.</summary>
    /// <param name="branch">The branch.</param>
    /// <returns>A sequence that emits each reflog entry.</returns>
    IObservable<GitRefLog> GetRefLog(GitBranch branch);
}

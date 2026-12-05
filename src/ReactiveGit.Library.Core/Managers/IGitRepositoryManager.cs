// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>A git repository on disk and the activity of the git commands run against it.</summary>
public interface IGitRepositoryManager
{
    /// <summary>Gets the output lines of commands that asked to be shown.</summary>
    IObservable<string> GitOutput { get; }

    /// <summary>Gets a sequence that emits after each git command that can change the repository finishes, before the command's own sequence completes.</summary>
    IObservable<RxVoid> GitUpdated { get; }

    /// <summary>Gets the path to the repository's working tree.</summary>
    string RepositoryPath { get; }
}

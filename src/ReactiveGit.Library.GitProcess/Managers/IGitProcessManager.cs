// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Managers;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Runs git commands against one repository.</summary>
public interface IGitProcessManager : IGitRepositoryManager
{
    /// <summary>Runs git with the given arguments and <see cref="GitRunOptions.Default"/>.</summary>
    /// <param name="gitArguments">The arguments to pass to git, each passed as is without shell quoting.</param>
    /// <returns>A cold sequence of git's standard output lines. It fails with a <see cref="Core.Exceptions.GitProcessException"/> when git exits with a non-zero code.</returns>
    IObservable<string> RunGit(IEnumerable<string> gitArguments);

    /// <summary>Runs git with the given arguments and options.</summary>
    /// <param name="gitArguments">The arguments to pass to git, each passed as is without shell quoting.</param>
    /// <param name="options">The options for this command.</param>
    /// <returns>A cold sequence of git's standard output lines. It fails with a <see cref="Core.Exceptions.GitProcessException"/> when git exits with a non-zero code.</returns>
    IObservable<string> RunGit(IEnumerable<string> gitArguments, GitRunOptions options);
}

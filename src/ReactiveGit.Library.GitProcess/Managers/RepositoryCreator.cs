// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.GitProcess.Helpers;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Creates repositories by running <c>git init</c>.</summary>
[System.Diagnostics.DebuggerDisplay("RepositoryCreator: {_processManagerFunc}")]
public sealed class RepositoryCreator : IRepositoryCreator
{
    /// <summary>Creates a process manager for a directory.</summary>
    private readonly Func<string, IGitProcessManager> _processManagerFunc;

    /// <summary>Initializes a new instance of the <see cref="RepositoryCreator"/> class.</summary>
    /// <param name="processManagerFunc">Creates a process manager for a directory.</param>
    public RepositoryCreator(Func<string, IGitProcessManager> processManagerFunc)
    {
        ArgumentNullException.ThrowIfNull(processManagerFunc);
        _processManagerFunc = processManagerFunc;
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> CreateRepository(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);

        return Signal.Lazy(() =>
        {
            if (!Directory.Exists(directoryPath))
            {
                return Signal.Fail<RxVoid>(new GitProcessException($"The directory '{directoryPath}' does not exist."));
            }

            return !FileHelper.IsDirectoryEmpty(directoryPath)
                ? Signal.Fail<RxVoid>(new GitProcessException($"The directory '{directoryPath}' is not empty."))
                : _processManagerFunc(directoryPath).RunGit(["init"], GitRunOptions.Shown).WhenDone();
        });
    }
}

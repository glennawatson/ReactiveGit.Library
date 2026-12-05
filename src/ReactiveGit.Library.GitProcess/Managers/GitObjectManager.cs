// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Resets to and checks out git objects by running git.</summary>
[System.Diagnostics.DebuggerDisplay("GitObjectManager: {_gitProcessManager}")]
public sealed class GitObjectManager : IGitObjectManager
{
    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="GitObjectManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public GitObjectManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Reset(IGitIdObject gitObject, ResetMode resetMode)
    {
        ArgumentNullException.ThrowIfNull(gitObject);

        var mode = resetMode switch
        {
            ResetMode.Soft => "--soft",
            ResetMode.Mixed => "--mixed",
            ResetMode.Hard => "--hard",
            _ => throw new ArgumentOutOfRangeException(nameof(resetMode), resetMode, "Unknown reset mode."),
        };

        return _gitProcessManager.RunGit(["reset", mode, gitObject.Sha], GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Checkout(IGitIdObject gitObject, bool force)
    {
        ArgumentNullException.ThrowIfNull(gitObject);

        List<string> arguments = ["checkout"];
        if (force)
        {
            arguments.Add("--force");
        }

        arguments.Add(gitObject.Sha);
        return _gitProcessManager.RunGit(arguments, GitRunOptions.Shown).WhenDone();
    }
}

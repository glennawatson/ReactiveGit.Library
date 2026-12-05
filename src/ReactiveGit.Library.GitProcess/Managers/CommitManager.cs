// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Creates commits by running git.</summary>
[System.Diagnostics.DebuggerDisplay("CommitManager: {_gitProcessManager}")]
public sealed class CommitManager : ICommitManager
{
    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="CommitManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public CommitManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Create(string message, GitUserDetails? author, GitUserDetails? committer)
    {
        ArgumentNullException.ThrowIfNull(message);

        var environment = new Dictionary<string, string>(StringComparer.Ordinal);
        if (author is not null)
        {
            environment["GIT_AUTHOR_NAME"] = author.Name;
            environment["GIT_AUTHOR_EMAIL"] = author.Email;
        }

        if (committer is not null)
        {
            environment["GIT_COMMITTER_NAME"] = committer.Name;
            environment["GIT_COMMITTER_EMAIL"] = committer.Email;
        }

        // The message goes through standard input so it needs no temporary file or shell quoting.
        return _gitProcessManager.RunGit(["commit", "--file=-"], new GitRunOptions { EnvironmentVariables = environment, ShowInOutput = true, StandardInput = message })
            .WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Amend(string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return _gitProcessManager.RunGit(["commit", "--amend", "--file=-"], GitRunOptions.Shown with { StandardInput = message })
            .WhenDone();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string> GetLastMessage()
    {
        // rev-parse fails when there is no commit yet, so an empty repository completes without a message.
        return _gitProcessManager.RunGit(["rev-parse", "--verify", "--quiet", "HEAD"])
            .Recover<string, GitProcessException>(static _ => Signal.None<string>())
            .Take(1)
            .FlatMap(_ => _gitProcessManager.RunGit(["log", "--format=%B", "-n", "1", "HEAD"]).CollectList())
            .Map(static lines => string.Join('\n', lines).Trim());
    }
}

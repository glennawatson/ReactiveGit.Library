// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Saves, applies and deletes stashes by running git.</summary>
[System.Diagnostics.DebuggerDisplay("StashManager: {_gitProcessManager}")]
public sealed class StashManager : IStashManager
{
    /// <summary>The git command that manages stashes.</summary>
    private const string StashCommand = "stash";

    /// <summary>The number of fields in each formatted stash line.</summary>
    private const int FieldCount = 5;

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="StashManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public StashManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<GitStash> GetStashes() =>
        _gitProcessManager.RunGit([StashCommand, "list", "--format=%gd%x1f%H%x1f%h%x1f%cI%x1f%gs"])
            .Map(ParseStash);

    /// <inheritdoc/>
    public IObservable<RxVoid> Save(string? message, bool includeUntracked)
    {
        List<string> arguments = [StashCommand, "push"];
        if (includeUntracked)
        {
            arguments.Add("--include-untracked");
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            arguments.AddRange(["--message", message]);
        }

        return _gitProcessManager.RunGit(arguments, GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> Apply(GitStash stash) => RunOnStash("apply", stash);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> Pop(GitStash stash) => RunOnStash("pop", stash);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> Drop(GitStash stash) => RunOnStash("drop", stash);

    /// <summary>Parses one formatted stash line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The stash.</returns>
    /// <exception cref="GitProcessException">The line or its date cannot be read.</exception>
    private static GitStash ParseStash(string line)
    {
        var fields = line.Split('\u001f');
        if (fields.Length != FieldCount)
        {
            throw new GitProcessException($"Cannot read the stash entry '{line}'.");
        }

        if (!DateTimeOffset.TryParse(fields[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new GitProcessException($"Cannot read the stash date '{fields[3]}'.");
        }

        return new(fields[0], fields[1], fields[2], fields[4], date);
    }

    /// <summary>Runs a stash sub-command against one stash.</summary>
    /// <param name="subCommand">The sub-command.</param>
    /// <param name="stash">The stash.</param>
    /// <returns>A sequence that emits once when git finishes.</returns>
    private IObservable<RxVoid> RunOnStash(string subCommand, GitStash stash)
    {
        ArgumentNullException.ThrowIfNull(stash);

        // The SHA would also name the stash for apply, but pop and drop need its stash@{n} reflog name.
        return _gitProcessManager.RunGit([StashCommand, subCommand, stash.Name], GitRunOptions.Shown).WhenDone();
    }
}

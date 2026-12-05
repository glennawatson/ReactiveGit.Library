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
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Reads remotes, fetches, pulls and pushes by running git.</summary>
[System.Diagnostics.DebuggerDisplay("RemoteManager: {_gitProcessManager}")]
public sealed class RemoteManager : IRemoteManager
{
    /// <summary>The git command that manages remotes.</summary>
    private const string RemoteCommand = "remote";

    /// <summary>The number of fields in a <c>git remote -v</c> line: name, URL and direction.</summary>
    private const int RemoteFieldCount = 3;

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="RemoteManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public RemoteManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<GitRemote> GetRemotes() =>
        _gitProcessManager.RunGit([RemoteCommand, "--verbose"]).CollectList().FlatMapValues(ParseRemotes);

    /// <inheritdoc/>
    public IObservable<RxVoid> AddRemote(string name, string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        return _gitProcessManager.RunGit([RemoteCommand, "add", "--", name, url], GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> RemoveRemote(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return _gitProcessManager.RunGit([RemoteCommand, "remove", name], GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> Fetch(string? remote, bool prune)
    {
        List<string> arguments = ["fetch", "--tags"];
        if (prune)
        {
            arguments.Add("--prune");
        }

        arguments.Add(remote ?? "--all");
        return _gitProcessManager.RunGit(arguments, GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<RxVoid> Pull(bool rebase) =>
        _gitProcessManager.RunGit(["pull", rebase ? "--rebase" : "--no-rebase"], GitRunOptions.Shown).WhenDone();

    /// <inheritdoc/>
    public IObservable<RxVoid> Push(GitBranch branch, string remote, bool setUpstream, bool forceWithLease)
    {
        ArgumentNullException.ThrowIfNull(branch);
        ArgumentException.ThrowIfNullOrWhiteSpace(remote);

        List<string> arguments = ["push"];
        if (setUpstream)
        {
            arguments.Add("--set-upstream");
        }

        if (forceWithLease)
        {
            arguments.Add("--force-with-lease");
        }

        arguments.AddRange([remote, $"refs/heads/{branch.FriendlyName}:refs/heads/{branch.FriendlyName}"]);
        return _gitProcessManager.RunGit(arguments, GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> PushTag(GitTag tag, string remote)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentException.ThrowIfNullOrWhiteSpace(remote);

        return _gitProcessManager.RunGit(["push", remote, $"refs/tags/{tag.Name}"], GitRunOptions.Shown).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<GitTrackingStatus> GetTrackingStatus(GitBranch branch)
    {
        ArgumentNullException.ThrowIfNull(branch);

        var none = new GitTrackingStatus(null, 0, 0);

        // A branch with no upstream makes rev-parse fail, which here means the branch tracks nothing.
        return _gitProcessManager.RunGit(["rev-parse", "--abbrev-ref", "--symbolic-full-name", $"{branch.FriendlyName}@{{upstream}}"])
            .Take(1)
            .FlatMap(upstream => _gitProcessManager.RunGit(["rev-list", "--left-right", "--count", $"{branch.FriendlyName}...{upstream}"])
                .Take(1)
                .Map(counts => ParseCounts(upstream, counts)))
            .Recover<GitTrackingStatus, GitProcessException>(_ => Signal.Emit(none))
            .DefaultIfEmpty(none);
    }

    /// <summary>Parses <c>git remote --verbose</c>, which prints a fetch line and a push line for each remote.</summary>
    /// <param name="lines">The output lines: name, URL and <c>(fetch)</c> or <c>(push)</c>.</param>
    /// <returns>The remotes in the order git listed them.</returns>
    private static List<GitRemote> ParseRemotes(IList<string> lines)
    {
        List<string> names = [];
        var fetchUrls = new Dictionary<string, string>(StringComparer.Ordinal);
        var pushUrls = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var fields = line.Split(['\t', ' '], StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != RemoteFieldCount)
            {
                continue;
            }

            if (!fetchUrls.ContainsKey(fields[0]) && !pushUrls.ContainsKey(fields[0]))
            {
                names.Add(fields[0]);
            }

            var urls = fields[2] == "(push)" ? pushUrls : fetchUrls;
            urls[fields[0]] = fields[1];
        }

        List<GitRemote> remotes = [with(names.Count)];
        foreach (var name in names)
        {
            remotes.Add(new(name, fetchUrls.GetValueOrDefault(name, string.Empty), pushUrls.GetValueOrDefault(name, string.Empty)));
        }

        return remotes;
    }

    /// <summary>Parses the ahead and behind counts that <c>rev-list --left-right --count</c> prints.</summary>
    /// <param name="upstream">The tracked branch.</param>
    /// <param name="counts">The output line, the two counts separated by a tab.</param>
    /// <returns>The tracking status.</returns>
    private static GitTrackingStatus ParseCounts(string upstream, string counts)
    {
        var fields = counts.Split('\t', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length == 2
            ? new(upstream, int.Parse(fields[0], CultureInfo.InvariantCulture), int.Parse(fields[1], CultureInfo.InvariantCulture))
            : new(upstream, 0, 0);
    }
}

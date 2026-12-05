// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Reads and changes branches by running git.</summary>
[System.Diagnostics.DebuggerDisplay("BranchManager: {CurrentBranch}")]
public sealed class BranchManager : IBranchManager
{
    /// <summary>The unit separator git is told to put between fields.</summary>
    private const char FieldSeparator = '\u001f';

    /// <summary>The record separator git is told to put after each commit message.</summary>
    private const char RecordSeparator = '\u001e';

    /// <summary>The number of fields in each formatted commit line.</summary>
    private const int CommitFieldCount = 9;

    /// <summary>
    /// The log format: hash, short hash, parents, strict ISO committer date, committer name and email, author name
    /// and email, and subject.
    /// </summary>
    private const string CommitFormat = "--format=%H%x1f%h%x1f%P%x1f%cI%x1f%cn%x1f%ce%x1f%an%x1f%ae%x1f%s";

    /// <summary>Publishes each branch checked out through this manager.</summary>
    private readonly Subject<GitBranch> _checkedOutBranch = new();

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="BranchManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public BranchManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    public IObservable<GitBranch> CurrentBranch => Observable.Defer(() => ReadCurrentBranch()).Concat(_checkedOutBranch);

    /// <inheritdoc/>
    public IObservable<Unit> CheckoutBranch(GitBranch branch, bool force)
    {
        ArgumentNullException.ThrowIfNull(branch);

        List<string> arguments = ["checkout"];
        if (force)
        {
            arguments.Add("--force");
        }

        arguments.Add(branch.FriendlyName);

        return _gitProcessManager.RunGit(arguments, GitRunOptions.Shown)
            .WhenDone()
            .Do(_ => _checkedOutBranch.OnNext(new(branch.FriendlyName, branch.IsRemote, isCheckedOut: true)));
    }

    /// <inheritdoc/>
    public IObservable<int> GetCommitCount(GitBranch branchName)
    {
        ArgumentNullException.ThrowIfNull(branchName);

        return _gitProcessManager.RunGit(["rev-list", "--count", branchName.FriendlyName])
            .LastAsync()
            .Select(static line => int.Parse(line, NumberStyles.Integer, CultureInfo.InvariantCulture));
    }

    /// <inheritdoc/>
    public IObservable<string> GetCommitMessageLong(GitCommit commit)
    {
        ArgumentNullException.ThrowIfNull(commit);

        return _gitProcessManager.RunGit(["log", "--format=%B", "-n", "1", commit.Sha])
            .ToList()
            .Select(static lines => string.Join('\n', lines).Trim());
    }

    /// <inheritdoc/>
    public IObservable<string> GetCommitMessagesAfterParent(GitCommit parent)
    {
        ArgumentNullException.ThrowIfNull(parent);

        // Each message ends with a record separator so multi-line messages split back into whole messages.
        return _gitProcessManager.RunGit(["log", "--format=%B%x1e", $"{parent.Sha}..HEAD"])
            .ToList()
            .SelectMany(static lines => string.Join('\n', lines)
                .Split(RecordSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
    }

    /// <inheritdoc/>
    public IObservable<GitCommit> GetCommitsForBranch(GitBranch? branch, int skip, int limit, GitLogOptions logOptions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(limit);

        var otherBranches = ((logOptions & GitLogOptions.BranchOnlyAndParent) == GitLogOptions.BranchOnlyAndParent)
            ? GetLocalBranches().Where(x => x != branch).Select(static x => x.FriendlyName).ToList()
            : Observable.Return<IList<string>>([]);

        return otherBranches
            .SelectMany(excluded => _gitProcessManager.RunGit(BuildLogArguments(branch, skip, limit, logOptions, excluded)))
            .Select(ParseCommit)
            .Where(static commit => commit is not null)
            .Select(static commit => commit!);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<GitBranch> GetLocalAndRemoteBranches() =>
        GetLocalBranches().Concat(GetRemoteBranches());

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<GitBranch> GetLocalBranches() =>
        _gitProcessManager.RunGit(["for-each-ref", "--format=%(HEAD)%1f%(refname:short)", "refs/heads"])
            .Select(static line =>
            {
                var separator = line.IndexOf(FieldSeparator, StringComparison.Ordinal);
                return new GitBranch(line[(separator + 1)..], isRemote: false, isCheckedOut: line.StartsWith('*'));
            });

    /// <inheritdoc/>
    public IObservable<GitBranch> GetRemoteBranch(GitBranch branch)
    {
        ArgumentNullException.ThrowIfNull(branch);

        return _gitProcessManager.RunGit(["rev-parse", "--abbrev-ref", "--symbolic-full-name", $"{branch.FriendlyName}@{{upstream}}"])
            .Where(static line => line.Length > 0)
            .Select(static line => new GitBranch(line, isRemote: true, isCheckedOut: false))
            .Catch<GitBranch, GitProcessException>(static _ => Observable.Empty<GitBranch>());
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<GitBranch> GetRemoteBranches() =>
        _gitProcessManager.RunGit(["for-each-ref", "--format=%(refname:short)%1f%(symref)", "refs/remotes"])
            .Select(static line => line.Split(FieldSeparator))

            // Symbolic refs such as origin/HEAD point at another remote branch, so they are not branches themselves.
            .Where(static fields => fields.Length == 2 && fields[1].Length == 0)
            .Select(static fields => new GitBranch(fields[0], isRemote: true, isCheckedOut: false));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<bool> IsMergeConflict() =>
        _gitProcessManager.RunGit(["ls-files", "--unmerged"]).Any();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<bool> IsWorkingDirectoryDirty() =>
        _gitProcessManager.RunGit(["status", "--porcelain", "--ignore-submodules=dirty", "--untracked-files=all"]).Any();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _checkedOutBranch.Dispose();

    /// <summary>Builds the git log arguments for a branch history query.</summary>
    /// <param name="branch">The branch, or <see langword="null"/> for <c>HEAD</c>.</param>
    /// <param name="skip">The number of commits to skip.</param>
    /// <param name="limit">The most commits to return, or 0 for no limit.</param>
    /// <param name="logOptions">Options that change which commits are returned.</param>
    /// <param name="excludedBranches">Branches whose commits are left out.</param>
    /// <returns>The arguments.</returns>
    private static List<string> BuildLogArguments(GitBranch? branch, int skip, int limit, GitLogOptions logOptions, IList<string> excludedBranches)
    {
        List<string> arguments = ["log", branch?.FriendlyName ?? "HEAD", CommitFormat, "--full-history"];

        if (skip > 0)
        {
            arguments.Add($"--skip={skip}");
        }

        if (limit > 0)
        {
            arguments.Add($"--max-count={limit}");
        }

        if ((logOptions & GitLogOptions.TopologicalOrder) == GitLogOptions.TopologicalOrder)
        {
            arguments.Add("--topo-order");
        }

        if ((logOptions & GitLogOptions.IncludeRemotes) == GitLogOptions.IncludeRemotes)
        {
            arguments.Add("--remotes");
        }

        if ((logOptions & GitLogOptions.IncludeMerges) != GitLogOptions.IncludeMerges)
        {
            arguments.Add("--no-merges");
            arguments.Add("--first-parent");
        }

        if (excludedBranches.Count > 0)
        {
            arguments.Add("--not");
            arguments.AddRange(excludedBranches);
        }

        // Ends the revision list so a branch name that matches a file name is not read as a path.
        arguments.Add("--");
        return arguments;
    }

    /// <summary>Reads the checked-out branch, reporting a detached HEAD as <c>HEAD</c>.</summary>
    /// <returns>A sequence that emits the branch.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IObservable<GitBranch> ReadCurrentBranch() =>
        _gitProcessManager.RunGit(["branch", "--show-current"])
            .ToList()
            .Select(static lines =>
            {
                // A detached HEAD has no current branch name, so it is reported as HEAD.
                var name = lines.Count > 0 && lines[0].Length > 0 ? lines[0] : "HEAD";
                return new GitBranch(name, isRemote: false, isCheckedOut: true);
            });

    /// <summary>Parses one formatted commit line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The commit, or <see langword="null"/> when the line is not a commit line.</returns>
    /// <exception cref="GitProcessException">The commit date cannot be read.</exception>
    private GitCommit? ParseCommit(string line)
    {
        var fields = line.Split(FieldSeparator);
        if (fields.Length != CommitFieldCount)
        {
            return null;
        }

        if (!DateTimeOffset.TryParse(fields[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out var commitDate))
        {
            throw new GitProcessException($"The commit date '{fields[3]}' is not a valid ISO 8601 date.");
        }

        var parents = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return new(this)
        {
            Sha = fields[0],
            ShaShort = fields[1],
            Parents = parents,
            DateTime = commitDate,
            Committer = new(fields[4], fields[5]),
            Author = new(fields[6], fields[7]),
            MessageShort = fields[8],
        };
    }
}

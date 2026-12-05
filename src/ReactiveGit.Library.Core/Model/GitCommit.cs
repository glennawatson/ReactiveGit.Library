// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Managers;

namespace ReactiveGit.Library.Core.Model;

/// <summary>A git commit. Two commits are equal when their SHAs match.</summary>
[DebuggerDisplay("{ShaShort,nq} {MessageShort,nq}")]
public sealed class GitCommit : IEquatable<GitCommit>, IGitIdObject
{
    /// <summary>The branch manager that reads the full commit message on demand.</summary>
    private readonly IBranchManager _branchManager;

    /// <summary>Initializes a new instance of the <see cref="GitCommit"/> class.</summary>
    /// <param name="branchManager">The branch manager used to read the full commit message.</param>
    public GitCommit(IBranchManager branchManager)
    {
        ArgumentNullException.ThrowIfNull(branchManager);
        _branchManager = branchManager;
    }

    /// <summary>Gets the author.</summary>
    public required GitUserDetails Author { get; init; }

    /// <summary>Gets the committer.</summary>
    public required GitUserDetails Committer { get; init; }

    /// <summary>Gets the commit date.</summary>
    public required DateTimeOffset DateTime { get; init; }

    /// <summary>Gets a sequence that reads the full commit message from git each time it is subscribed to.</summary>
    public IObservable<string> MessageLong => _branchManager.GetCommitMessageLong(this);

    /// <summary>Gets the commit subject line.</summary>
    public required string MessageShort { get; init; }

    /// <summary>Gets the parent commit SHAs.</summary>
    public required IReadOnlyList<string> Parents { get; init; }

    /// <summary>Gets the names that point at this commit, such as <c>HEAD -&gt; main</c>, <c>origin/main</c> and <c>tag: v1.0</c>.</summary>
    public IReadOnlyList<string> References { get; init; } = [];

    /// <inheritdoc/>
    public required string Sha { get; init; }

    /// <inheritdoc/>
    public required string ShaShort { get; init; }

    /// <summary>Compares two commits by SHA.</summary>
    /// <param name="left">The first commit.</param>
    /// <param name="right">The second commit.</param>
    /// <returns><see langword="true"/> when the SHAs match.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GitCommit? left, GitCommit? right) => Equals(left, right);

    /// <summary>Compares two commits by SHA.</summary>
    /// <param name="left">The first commit.</param>
    /// <param name="right">The second commit.</param>
    /// <returns><see langword="true"/> when the SHAs differ.</returns>
    public static bool operator !=(GitCommit? left, GitCommit? right) => !Equals(left, right);

    /// <inheritdoc/>
    public bool Equals(GitCommit? other) =>
        other is not null && string.Equals(Sha, other.Sha, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is GitCommit other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Sha);

    /// <inheritdoc/>
    public override string ToString() => $"{ShaShort} {MessageShort}";
}

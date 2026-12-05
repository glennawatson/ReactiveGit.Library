// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace ReactiveGit.Library.Core.Model;

/// <summary>A local or remote git branch. Two branches are equal when their names match.</summary>
[DebuggerDisplay("{FriendlyName}")]
public sealed class GitBranch : IEquatable<GitBranch>
{
    /// <summary>Initializes a new instance of the <see cref="GitBranch"/> class.</summary>
    /// <param name="friendlyName">The short branch name, such as <c>main</c> or <c>origin/main</c>.</param>
    /// <param name="isRemote">Whether the branch is a remote-tracking branch.</param>
    /// <param name="isCheckedOut">Whether the branch is checked out.</param>
    public GitBranch(string friendlyName, bool isRemote, bool isCheckedOut)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(friendlyName);
        FriendlyName = friendlyName;
        IsRemote = isRemote;
        IsCheckedOut = isCheckedOut;
    }

    /// <summary>Gets the short branch name.</summary>
    public string FriendlyName { get; }

    /// <summary>Gets a value indicating whether the branch is checked out.</summary>
    public bool IsCheckedOut { get; }

    /// <summary>Gets a value indicating whether the branch is a remote-tracking branch.</summary>
    public bool IsRemote { get; }

    /// <summary>Compares two branches by name.</summary>
    /// <param name="left">The first branch.</param>
    /// <param name="right">The second branch.</param>
    /// <returns><see langword="true"/> when the names match.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(GitBranch? left, GitBranch? right) => Equals(left, right);

    /// <summary>Compares two branches by name.</summary>
    /// <param name="left">The first branch.</param>
    /// <param name="right">The second branch.</param>
    /// <returns><see langword="true"/> when the names differ.</returns>
    public static bool operator !=(GitBranch? left, GitBranch? right) => !Equals(left, right);

    /// <inheritdoc/>
    public bool Equals(GitBranch? other) =>
        other is not null && string.Equals(FriendlyName, other.FriendlyName, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is GitBranch other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(FriendlyName);

    /// <inheritdoc/>
    public override string ToString() => FriendlyName;
}

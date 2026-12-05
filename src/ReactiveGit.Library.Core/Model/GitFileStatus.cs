// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>The state of one file in the working copy.</summary>
/// <param name="Path">The path relative to the working tree, with forward slashes.</param>
/// <param name="OriginalPath">The path before a rename or copy, or <see langword="null"/>.</param>
/// <param name="StagedState">How the staged version differs from the last commit.</param>
/// <param name="UnstagedState">How the working tree version differs from the staged version.</param>
[System.Diagnostics.DebuggerDisplay("{StagedState}/{UnstagedState} {Path,nq}")]
public sealed record GitFileStatus(string Path, string? OriginalPath, GitFileState StagedState, GitFileState UnstagedState)
{
    /// <summary>Gets a value indicating whether the file has changes in the staging area.</summary>
    public bool IsStaged => StagedState is not (GitFileState.Unmodified or GitFileState.Untracked or GitFileState.Conflicted);

    /// <summary>Gets a value indicating whether the file has changes that are not staged, including an untracked file.</summary>
    public bool IsUnstaged => UnstagedState is not GitFileState.Unmodified;

    /// <summary>Gets a value indicating whether the file has merge conflicts.</summary>
    public bool IsConflicted => StagedState is GitFileState.Conflicted || UnstagedState is GitFileState.Conflicted;
}

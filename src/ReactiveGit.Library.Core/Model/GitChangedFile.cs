// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>A file that a commit changed.</summary>
/// <param name="Path">The path relative to the working tree after the commit.</param>
/// <param name="OriginalPath">The path before a rename or copy, or <see langword="null"/>.</param>
/// <param name="State">How the commit changed the file.</param>
[System.Diagnostics.DebuggerDisplay("{State} {Path,nq}")]
public sealed record GitChangedFile(string Path, string? OriginalPath, GitFileState State);

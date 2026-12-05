// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>How a local branch compares with the remote branch it tracks.</summary>
/// <param name="Upstream">The tracked remote branch, such as <c>origin/main</c>, or <see langword="null"/> when the branch tracks none.</param>
/// <param name="Ahead">The number of local commits that the remote branch does not have.</param>
/// <param name="Behind">The number of remote commits that the local branch does not have.</param>
[System.Diagnostics.DebuggerDisplay("{Upstream,nq} +{Ahead} -{Behind}")]
public sealed record GitTrackingStatus(string? Upstream, int Ahead, int Behind);

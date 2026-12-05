// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>A stash entry: a saved set of changes that were taken out of the working copy.</summary>
/// <param name="Name">The stash name, such as <c>stash@{0}</c>.</param>
/// <param name="Sha">The SHA of the stash commit.</param>
/// <param name="ShaShort">The abbreviated SHA of the stash commit.</param>
/// <param name="Message">The stash message.</param>
/// <param name="DateTime">When the stash was saved.</param>
[System.Diagnostics.DebuggerDisplay("{Name,nq} {Message,nq}")]
public sealed record GitStash(string Name, string Sha, string ShaShort, string Message, DateTimeOffset DateTime) : IGitIdObject;

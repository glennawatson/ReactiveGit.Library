// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>A remote repository that this repository fetches from and pushes to.</summary>
/// <param name="Name">The remote name, such as <c>origin</c>.</param>
/// <param name="FetchUrl">The URL git fetches from.</param>
/// <param name="PushUrl">The URL git pushes to.</param>
[System.Diagnostics.DebuggerDisplay("{Name,nq} {FetchUrl,nq}")]
public sealed record GitRemote(string Name, string FetchUrl, string PushUrl);

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>The name and email of a commit author or committer.</summary>
/// <param name="Name">The person's name.</param>
/// <param name="Email">The person's email address.</param>
[System.Diagnostics.DebuggerDisplay("GitUserDetails: {ToString(),nq}")]
public sealed record GitUserDetails(string Name, string Email);

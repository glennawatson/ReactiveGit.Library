// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>An entry in a branch's reflog.</summary>
/// <param name="Sha">The commit SHA the entry points at.</param>
/// <param name="ShaShort">The abbreviated commit SHA.</param>
/// <param name="Action">The operation that moved the branch, such as <c>commit</c> or <c>checkout</c>.</param>
/// <param name="MessageShort">The rest of the reflog subject after the operation.</param>
/// <param name="DateTime">When the entry was recorded.</param>
[System.Diagnostics.DebuggerDisplay("GitRefLog: {ToString(),nq}")]
public sealed record GitRefLog(string Sha, string ShaShort, string Action, string MessageShort, DateTimeOffset DateTime) : IGitIdObject;

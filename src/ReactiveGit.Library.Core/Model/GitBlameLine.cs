// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>One line of a file and the commit that last changed it.</summary>
/// <param name="LineNumber">The one-based line number in the file.</param>
/// <param name="Sha">The SHA of the commit that last changed the line.</param>
/// <param name="ShaShort">The abbreviated SHA.</param>
/// <param name="Author">The author of that commit.</param>
/// <param name="DateTime">When that commit was authored.</param>
/// <param name="Summary">The subject line of that commit.</param>
/// <param name="Content">The text of the line.</param>
[System.Diagnostics.DebuggerDisplay("{LineNumber} {ShaShort,nq} {Content,nq}")]
public sealed record GitBlameLine(int LineNumber, string Sha, string ShaShort, string Author, DateTimeOffset DateTime, string Summary, string Content) : IGitIdObject;

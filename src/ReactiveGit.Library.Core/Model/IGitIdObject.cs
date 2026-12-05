// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>A git object identified by a SHA.</summary>
public interface IGitIdObject
{
    /// <summary>Gets the full SHA.</summary>
    string Sha { get; }

    /// <summary>Gets the abbreviated SHA.</summary>
    string ShaShort { get; }
}

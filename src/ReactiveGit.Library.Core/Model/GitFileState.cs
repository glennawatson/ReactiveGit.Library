// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>How a file differs between two versions, such as the last commit and the staging area.</summary>
public enum GitFileState
{
    /// <summary>The file is the same in both versions.</summary>
    Unmodified = 0,

    /// <summary>The file content changed.</summary>
    Modified = 1,

    /// <summary>The file changed type, for example from a regular file to a symbolic link.</summary>
    TypeChanged = 2,

    /// <summary>The file is new.</summary>
    Added = 3,

    /// <summary>The file was removed.</summary>
    Deleted = 4,

    /// <summary>The file was moved, and may also have changed.</summary>
    Renamed = 5,

    /// <summary>The file was copied from another file.</summary>
    Copied = 6,

    /// <summary>The file has merge conflicts to resolve.</summary>
    Conflicted = 7,

    /// <summary>Git does not track the file.</summary>
    Untracked = 8,
}

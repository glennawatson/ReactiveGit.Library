// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>Options that change which commits a log returns and in what order.</summary>
[Flags]
public enum GitLogOptions
{
    /// <summary>First-parent history without merge commits, newest first.</summary>
    None = 0,

    /// <summary>Shows no parent before all of its children.</summary>
    TopologicalOrder = 1 << 0,

    /// <summary>Includes merge commits and follows every parent.</summary>
    IncludeMerges = 1 << 1,

    /// <summary>Includes commits reachable from remote-tracking branches.</summary>
    IncludeRemotes = 1 << 2,

    /// <summary>Shows only commits that are not on any other local branch.</summary>
    BranchOnlyAndParent = 1 << 3,

    /// <summary>Includes commits reachable from every local branch, remote branch and tag, as a full commit graph shows.</summary>
    AllReferences = 1 << 4,
}

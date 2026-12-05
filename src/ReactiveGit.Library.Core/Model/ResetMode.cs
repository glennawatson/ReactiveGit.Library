// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>How <c>git reset</c> treats the index and working tree.</summary>
public enum ResetMode
{
    /// <summary>Moves the branch only. The index and working tree keep their changes.</summary>
    Soft = 0,

    /// <summary>Moves the branch and resets the index. The working tree keeps its changes.</summary>
    Mixed = 1,

    /// <summary>Moves the branch and discards changes in the index and working tree.</summary>
    Hard = 2,
}

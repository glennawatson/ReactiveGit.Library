// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Model;

/// <summary>Where a patch is applied.</summary>
public enum PatchTarget
{
    /// <summary>Applies the patch to the staging area only, which stages or unstages the change.</summary>
    StagingArea = 0,

    /// <summary>Applies the patch to the files in the working tree only, which changes or discards the change.</summary>
    WorkingTree = 1,
}

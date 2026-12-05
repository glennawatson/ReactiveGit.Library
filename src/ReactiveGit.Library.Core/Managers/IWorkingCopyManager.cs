// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Reads and changes the files in the working tree and the staging area.</summary>
public interface IWorkingCopyManager
{
    /// <summary>Reads the state of every changed, untracked or conflicted file.</summary>
    /// <returns>A sequence that emits each file that is not clean.</returns>
    IObservable<GitFileStatus> GetStatus();

    /// <summary>Stages files, including new and deleted files.</summary>
    /// <param name="paths">The paths relative to the working tree.</param>
    /// <returns>A sequence that emits once when the files are staged.</returns>
    IObservable<RxVoid> Stage(IEnumerable<string> paths);

    /// <summary>Stages every change in the working tree.</summary>
    /// <returns>A sequence that emits once when the changes are staged.</returns>
    IObservable<RxVoid> StageAll();

    /// <summary>Takes files out of the staging area and leaves the working tree as it is.</summary>
    /// <param name="paths">The paths relative to the working tree.</param>
    /// <returns>A sequence that emits once when the files are unstaged.</returns>
    IObservable<RxVoid> Unstage(IEnumerable<string> paths);

    /// <summary>Throws away the unstaged changes to tracked files and deletes untracked files.</summary>
    /// <param name="paths">The paths relative to the working tree.</param>
    /// <returns>A sequence that emits once when the changes are gone.</returns>
    IObservable<RxVoid> Discard(IEnumerable<string> paths);

    /// <summary>Reads the unified diff of one file.</summary>
    /// <param name="path">The path relative to the working tree.</param>
    /// <param name="staged"><see langword="true"/> for the staged changes; <see langword="false"/> for the unstaged changes, including an untracked file.</param>
    /// <returns>A sequence that emits each line of the diff.</returns>
    IObservable<string> GetDiff(string path, bool staged);

    /// <summary>Applies a unified diff patch, which stages, unstages or discards part of a file.</summary>
    /// <param name="patch">The patch text, with the file header and one or more hunks.</param>
    /// <param name="target">Where to apply the patch.</param>
    /// <param name="reverse"><see langword="true"/> to undo the patch instead of applying it.</param>
    /// <returns>A sequence that emits once when the patch is applied.</returns>
    IObservable<RxVoid> ApplyPatch(string patch, PatchTarget target, bool reverse);
}

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Reads what commits changed: their files, their diffs, the history of a file and who last changed each line.</summary>
public interface IHistoryManager
{
    /// <summary>Reads the files a commit changed. A merge commit is compared with its first parent.</summary>
    /// <param name="commit">The commit.</param>
    /// <returns>A sequence that emits each changed file.</returns>
    IObservable<GitChangedFile> GetChangedFiles(IGitIdObject commit);

    /// <summary>Reads the unified diff of a commit. A merge commit is compared with its first parent.</summary>
    /// <param name="commit">The commit.</param>
    /// <param name="path">One file to show, or <see langword="null"/> for every file.</param>
    /// <returns>A sequence that emits each line of the diff.</returns>
    IObservable<string> GetCommitDiff(IGitIdObject commit, string? path);

    /// <summary>Reads the commits that changed a file, newest first, following the file across renames.</summary>
    /// <param name="path">The path relative to the working tree.</param>
    /// <param name="limit">The most commits to read, or zero for no limit.</param>
    /// <returns>A sequence that emits each commit.</returns>
    IObservable<GitCommit> GetFileHistory(string path, int limit);

    /// <summary>Reads each line of a file with the commit that last changed it.</summary>
    /// <param name="path">The path relative to the working tree.</param>
    /// <param name="revision">The commit to read the file at, or <see langword="null"/> for the working tree.</param>
    /// <returns>A sequence that emits each line in order.</returns>
    IObservable<GitBlameLine> Blame(string path, IGitIdObject? revision);
}

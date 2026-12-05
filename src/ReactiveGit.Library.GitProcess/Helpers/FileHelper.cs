// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.GitProcess.Helpers;

/// <summary>File system helpers.</summary>
public static class FileHelper
{
    /// <summary>Checks whether a directory has no files and no subdirectories.</summary>
    /// <param name="path">The directory to check.</param>
    /// <returns><see langword="true"/> when the directory is empty.</returns>
    public static bool IsDirectoryEmpty(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
        return !entries.MoveNext();
    }
}

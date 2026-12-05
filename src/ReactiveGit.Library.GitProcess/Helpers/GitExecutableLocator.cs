// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace ReactiveGit.Library.GitProcess.Helpers;

/// <summary>Finds the git executable on the current machine.</summary>
public static class GitExecutableLocator
{
    /// <summary>The git executable found by the first lookup.</summary>
    private static readonly Lazy<string?> GitExecutable = new(FindGitExecutableUncached, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Gets the full path of the git executable. The first lookup is cached for the life of the process.</summary>
    /// <returns>The path to git, or <see langword="null"/> when git cannot be found.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? FindGitExecutable() => GitExecutable.Value;

    /// <summary>Searches the <c>PATH</c> directories, then the standard Git for Windows install folders.</summary>
    /// <param name="pathVariable">The value of the <c>PATH</c> environment variable.</param>
    /// <param name="isWindows">Whether to search with Windows file names and install folders.</param>
    /// <param name="fileExists">Checks whether a file exists.</param>
    /// <returns>The path to git, or <see langword="null"/> when git cannot be found.</returns>
    public static string? FindGitExecutable(string? pathVariable, bool isWindows, Func<string, bool> fileExists)
    {
        ArgumentNullException.ThrowIfNull(fileExists);

        var executableName = isWindows ? "git.exe" : "git";
        if (!string.IsNullOrEmpty(pathVariable))
        {
            foreach (var directory in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var candidate = Path.Combine(directory.Trim('"'), executableName);
                if (fileExists(candidate))
                {
                    return candidate;
                }
            }
        }

        if (!isWindows)
        {
            return null;
        }

        // Git for Windows installs per machine under Program Files, or per user under the local Programs folder.
        Environment.SpecialFolder[] roots = [Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86];
        foreach (var root in roots)
        {
            var candidate = Path.Combine(Environment.GetFolderPath(root), "Git", "cmd", executableName);
            if (fileExists(candidate))
            {
                return candidate;
            }
        }

        var userInstall = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Git", "cmd", executableName);
        return fileExists(userInstall) ? userInstall : null;
    }

    /// <summary>Searches for git using this process's PATH and operating system.</summary>
    /// <returns>The path to git, or <see langword="null"/> when git cannot be found.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? FindGitExecutableUncached() =>
        FindGitExecutable(Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows(), File.Exists);
}

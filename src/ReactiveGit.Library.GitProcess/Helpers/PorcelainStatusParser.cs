// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.GitProcess.Helpers;

/// <summary>Parses the lines of <c>git status --porcelain=v2</c> and the letters of <c>--name-status</c>.</summary>
internal static class PorcelainStatusParser
{
    /// <summary>The number of space-separated fields before the path on an ordinary changed entry.</summary>
    private const int OrdinaryFields = 8;

    /// <summary>The number of space-separated fields before the path on a renamed or copied entry.</summary>
    private const int RenamedFields = 9;

    /// <summary>The number of space-separated fields before the path on an unmerged entry.</summary>
    private const int UnmergedFields = 10;

    /// <summary>The index where the path starts on an untracked entry, after <c>? </c>.</summary>
    private const int UntrackedPathStart = 2;

    /// <summary>The index of the letter for the staged state.</summary>
    private const int StagedLetter = 2;

    /// <summary>The index of the letter for the unstaged state.</summary>
    private const int UnstagedLetter = 3;

    /// <summary>Parses one status line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The file status, or <see langword="null"/> for a header or ignored entry.</returns>
    internal static GitFileStatus? Parse(string line) => line.Length < UntrackedPathStart ? null : line[0] switch
    {
        '1' => ParseChanged(line, OrdinaryFields, renamed: false),
        '2' => ParseChanged(line, RenamedFields, renamed: true),
        'u' => ParseUnmerged(line),
        '?' => new(GitPathText.Unquote(line[UntrackedPathStart..]), null, GitFileState.Untracked, GitFileState.Untracked),
        _ => null,
    };

    /// <summary>Reads one state letter as git prints it in status and name-status output.</summary>
    /// <param name="letter">The letter.</param>
    /// <returns>The state.</returns>
    internal static GitFileState ToState(char letter) => letter switch
    {
        'M' => GitFileState.Modified,
        'T' => GitFileState.TypeChanged,
        'A' => GitFileState.Added,
        'D' => GitFileState.Deleted,
        'R' => GitFileState.Renamed,
        'C' => GitFileState.Copied,
        'U' => GitFileState.Conflicted,
        '?' => GitFileState.Untracked,
        _ => GitFileState.Unmodified,
    };

    /// <summary>Parses an ordinary, renamed or copied entry.</summary>
    /// <param name="line">The line.</param>
    /// <param name="fieldsBeforePath">The number of fields before the path.</param>
    /// <param name="renamed">Whether the entry ends with a tab and the original path.</param>
    /// <returns>The file status, or <see langword="null"/> when the line is cut short.</returns>
    private static GitFileStatus? ParseChanged(string line, int fieldsBeforePath, bool renamed)
    {
        var path = SkipFields(line, fieldsBeforePath);
        if (path is null)
        {
            return null;
        }

        string? originalPath = null;
        if (renamed)
        {
            var tab = path.IndexOf('\t', StringComparison.Ordinal);
            if (tab < 0)
            {
                return null;
            }

            originalPath = GitPathText.Unquote(path[(tab + 1)..]);
            path = path[..tab];
        }

        return new(GitPathText.Unquote(path), originalPath, ToState(line[StagedLetter]), ToState(line[UnstagedLetter]));
    }

    /// <summary>Parses an unmerged entry.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The file status, or <see langword="null"/> when the line is cut short.</returns>
    private static GitFileStatus? ParseUnmerged(string line)
    {
        var path = SkipFields(line, UnmergedFields);
        return path is null ? null : new(GitPathText.Unquote(path), null, GitFileState.Conflicted, GitFileState.Conflicted);
    }

    /// <summary>Returns the text after a number of space-separated fields. The path itself may hold spaces.</summary>
    /// <param name="line">The line.</param>
    /// <param name="count">The number of fields to skip.</param>
    /// <returns>The rest of the line, or <see langword="null"/> when the line has too few fields.</returns>
    private static string? SkipFields(string line, int count)
    {
        var index = 0;
        for (var field = 0; field < count; field++)
        {
            index = line.IndexOf(' ', index);
            if (index < 0)
            {
                return null;
            }

            index++;
        }

        return line[index..];
    }
}

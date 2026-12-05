// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.GitProcess.Helpers;

/// <summary>The <c>git log</c> format that every commit list uses, and the parser for its lines.</summary>
internal static class GitLogFormat
{
    /// <summary>The format argument. Fields are separated by the unit separator character, which commit text cannot hold.</summary>
    internal const string Argument = "--format=%H%x1f%h%x1f%P%x1f%cI%x1f%cn%x1f%ce%x1f%an%x1f%ae%x1f%D%x1f%s";

    /// <summary>Separates the fields of one formatted line.</summary>
    private const char FieldSeparator = '\u001f';

    /// <summary>The number of fields in each formatted line.</summary>
    private const int FieldCount = 10;

    /// <summary>Separates the names in the reference field.</summary>
    private const string ReferenceSeparator = ", ";

    /// <summary>Parses one formatted line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="branchManager">The branch manager that commits use to read their full message.</param>
    /// <returns>The commit, or <see langword="null"/> when the line is not a formatted commit line.</returns>
    /// <exception cref="GitProcessException">The commit date is not a valid ISO 8601 date.</exception>
    internal static GitCommit? Parse(string line, IBranchManager branchManager)
    {
        var fields = line.Split(FieldSeparator);
        if (fields.Length != FieldCount)
        {
            return null;
        }

        if (!DateTimeOffset.TryParse(fields[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out var commitDate))
        {
            throw new GitProcessException($"The commit date '{fields[3]}' is not a valid ISO 8601 date.");
        }

        return new(branchManager)
        {
            Sha = fields[0],
            ShaShort = fields[1],
            Parents = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries),
            DateTime = commitDate,
            Committer = new(fields[4], fields[5]),
            Author = new(fields[6], fields[7]),
            References = fields[8].Split(ReferenceSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            MessageShort = fields[9],
        };
    }
}

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Reactive.Linq;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Reads reflogs by running git.</summary>
[System.Diagnostics.DebuggerDisplay("RefLogManager: {_gitProcessManager}")]
public sealed class RefLogManager : IRefLogManager
{
    /// <summary>The number of fields in each formatted reflog line.</summary>
    private const int FieldCount = 4;

    /// <summary>The length of the <c>@{</c> marker that starts the date in a reflog selector.</summary>
    private const int DateMarkerLength = 2;

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>Initializes a new instance of the <see cref="RefLogManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    public RefLogManager(IGitProcessManager gitProcessManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        _gitProcessManager = gitProcessManager;
    }

    /// <inheritdoc/>
    public IObservable<GitRefLog> GetRefLog(GitBranch branch)
    {
        ArgumentNullException.ThrowIfNull(branch);

        // With --date set, %gd shows the entry as name@{date}, which carries when the branch moved.
        string[] arguments = ["reflog", "show", "--date=iso-strict", "--format=%H%x1f%h%x1f%gd%x1f%gs", branch.FriendlyName, "--"];
        return _gitProcessManager.RunGit(arguments).Select(ParseEntry);
    }

    /// <summary>Parses one formatted reflog line.</summary>
    /// <param name="line">The line in the format <c>sha, short sha, name@{date}, subject</c> separated by unit separators.</param>
    /// <returns>The reflog entry.</returns>
    /// <exception cref="GitProcessException">The line or its date cannot be read.</exception>
    internal static GitRefLog ParseEntry(string line)
    {
        var fields = line.Split('\u001f');
        if (fields.Length != FieldCount)
        {
            throw new GitProcessException($"Cannot read the reflog entry '{line}'.");
        }

        var selector = fields[2];
        var dateStart = selector.LastIndexOf("@{", StringComparison.Ordinal);
        if (dateStart < 0
            || !selector.EndsWith('}')
            || !DateTimeOffset.TryParse(
                selector.AsSpan(dateStart + DateMarkerLength, selector.Length - dateStart - DateMarkerLength - 1),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            throw new GitProcessException($"Cannot read the reflog date in '{selector}'.");
        }

        // The subject looks like "commit: message"; some operations, such as "branch: Created from HEAD", follow the same shape.
        var subject = fields[3];
        var colon = subject.IndexOf(':', StringComparison.Ordinal);
        var action = colon < 0 ? subject : subject[..colon];
        var message = colon < 0 ? string.Empty : subject[(colon + 1)..].Trim();

        return new(fields[0], fields[1], action, message, date);
    }
}

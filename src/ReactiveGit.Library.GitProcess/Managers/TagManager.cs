// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Reads tags by running git.</summary>
[System.Diagnostics.DebuggerDisplay("TagManager: {_processManager}")]
public sealed class TagManager : ITagManager
{
    /// <summary>The number of fields in each formatted tag line.</summary>
    private const int FieldCount = 4;

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _processManager;

    /// <summary>Initializes a new instance of the <see cref="TagManager"/> class.</summary>
    /// <param name="processManager">The process manager that runs git.</param>
    public TagManager(IGitProcessManager processManager)
    {
        ArgumentNullException.ThrowIfNull(processManager);
        _processManager = processManager;
    }

    /// <inheritdoc/>
    public IObservable<GitTag> GetTags()
    {
        // creatordate is the tagger date for annotated tags and the commit date for lightweight tags, which have no tagger.
        string[] arguments = ["for-each-ref", "--format=%(refname:short)%1f%(creatordate:iso-strict)%1f%(objectname)%1f%(objectname:short)", "refs/tags"];
        return _processManager.RunGit(arguments).Map(ParseTag);
    }

    /// <inheritdoc/>
    public IObservable<string> GetMessage(GitTag gitTag)
    {
        ArgumentNullException.ThrowIfNull(gitTag);

        return _processManager.RunGit(["for-each-ref", "--format=%(contents)", $"refs/tags/{gitTag.Name}"])
            .ToList()
            .Map(static lines => string.Join('\n', lines).Trim());
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> CreateTag(string name, IGitIdObject? target, string? message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        List<string> arguments = ["tag"];
        var options = GitRunOptions.Shown;
        if (message is not null)
        {
            // The message goes through standard input, which makes git create an annotated tag.
            arguments.AddRange(["--annotate", "--file=-"]);
            options = options with { StandardInput = message };
        }

        arguments.Add(name);
        if (target is not null)
        {
            arguments.Add(target.Sha);
        }

        return _processManager.RunGit(arguments, options).WhenDone();
    }

    /// <inheritdoc/>
    public IObservable<RxVoid> DeleteTag(GitTag gitTag)
    {
        ArgumentNullException.ThrowIfNull(gitTag);

        return _processManager.RunGit(["tag", "--delete", gitTag.Name], GitRunOptions.Shown).WhenDone();
    }

    /// <summary>Parses one formatted tag line.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The tag.</returns>
    /// <exception cref="GitProcessException">The line or its date cannot be read.</exception>
    private GitTag ParseTag(string line)
    {
        var fields = line.Split('\u001f');
        if (fields.Length != FieldCount)
        {
            throw new GitProcessException($"Cannot read the tag entry '{line}'.");
        }

        if (!DateTimeOffset.TryParse(fields[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out var tagDate))
        {
            throw new GitProcessException($"Cannot read the tag date '{fields[1]}'.");
        }

        return new(this, fields[0], fields[3], fields[2], tagDate);
    }
}

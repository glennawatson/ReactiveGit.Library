// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Managers;

namespace ReactiveGit.Library.Core.Model;

/// <summary>A git tag.</summary>
[System.Diagnostics.DebuggerDisplay("{Name,nq} {ShaShort,nq}")]
public sealed class GitTag : IGitIdObject
{
    /// <summary>The tag manager that reads the tag message on demand.</summary>
    private readonly ITagManager _tagManager;

    /// <summary>Initializes a new instance of the <see cref="GitTag"/> class.</summary>
    /// <param name="tagManager">The tag manager used to read the tag message.</param>
    /// <param name="name">The tag name.</param>
    /// <param name="shaShort">The abbreviated SHA of the tag object.</param>
    /// <param name="sha">The SHA of the tag object.</param>
    /// <param name="dateTime">The tagger date for annotated tags, or the commit date for lightweight tags.</param>
    public GitTag(ITagManager tagManager, string name, string shaShort, string sha, DateTimeOffset dateTime)
    {
        ArgumentNullException.ThrowIfNull(tagManager);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _tagManager = tagManager;
        Name = name;
        Sha = sha;
        ShaShort = shaShort;
        DateTime = dateTime;
    }

    /// <inheritdoc/>
    public string Sha { get; }

    /// <inheritdoc/>
    public string ShaShort { get; }

    /// <summary>Gets the tagger date for annotated tags, or the commit date for lightweight tags.</summary>
    public DateTimeOffset DateTime { get; }

    /// <summary>Gets a sequence that reads the tag message from git each time it is subscribed to.</summary>
    public IObservable<string> Message => _tagManager.GetMessage(this);

    /// <summary>Gets the tag name.</summary>
    public string Name { get; }

    /// <inheritdoc/>
    public override string ToString() => Name;
}

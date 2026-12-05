// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Reads tags.</summary>
public interface ITagManager
{
    /// <summary>Reads every tag.</summary>
    /// <returns>A sequence that emits each tag.</returns>
    IObservable<GitTag> GetTags();

    /// <summary>Reads the message of a tag, or the message of the tagged commit for a lightweight tag.</summary>
    /// <param name="gitTag">The tag.</param>
    /// <returns>A sequence that emits the message.</returns>
    IObservable<string> GetMessage(GitTag gitTag);

    /// <summary>Creates a tag.</summary>
    /// <param name="name">The tag name.</param>
    /// <param name="target">The commit to tag, or <see langword="null"/> for the current commit.</param>
    /// <param name="message">The message of an annotated tag, or <see langword="null"/> for a lightweight tag.</param>
    /// <returns>A sequence that emits once when the tag is created.</returns>
    IObservable<RxVoid> CreateTag(string name, IGitIdObject? target, string? message);

    /// <summary>Deletes a local tag.</summary>
    /// <param name="gitTag">The tag.</param>
    /// <returns>A sequence that emits once when the tag is deleted.</returns>
    IObservable<RxVoid> DeleteTag(GitTag gitTag);
}

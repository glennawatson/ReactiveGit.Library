// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Reads remotes and moves commits between this repository and its remotes.</summary>
public interface IRemoteManager
{
    /// <summary>Reads every remote.</summary>
    /// <returns>A sequence that emits each remote.</returns>
    IObservable<GitRemote> GetRemotes();

    /// <summary>Adds a remote.</summary>
    /// <param name="name">The remote name.</param>
    /// <param name="url">The remote URL.</param>
    /// <returns>A sequence that emits once when the remote is added.</returns>
    IObservable<RxVoid> AddRemote(string name, string url);

    /// <summary>Removes a remote and its remote-tracking branches.</summary>
    /// <param name="name">The remote name.</param>
    /// <returns>A sequence that emits once when the remote is removed.</returns>
    IObservable<RxVoid> RemoveRemote(string name);

    /// <summary>Downloads new commits, branches and tags.</summary>
    /// <param name="remote">The remote to fetch, or <see langword="null"/> to fetch every remote.</param>
    /// <param name="prune"><see langword="true"/> to delete remote-tracking branches that no longer exist on the remote.</param>
    /// <returns>A sequence that emits once when the fetch finishes.</returns>
    IObservable<RxVoid> Fetch(string? remote, bool prune);

    /// <summary>Fetches the tracked remote branch and brings its commits into the current branch.</summary>
    /// <param name="rebase"><see langword="true"/> to rebase local commits on top; <see langword="false"/> to merge.</param>
    /// <returns>A sequence that emits once when the pull finishes.</returns>
    IObservable<RxVoid> Pull(bool rebase);

    /// <summary>Uploads a local branch to a remote.</summary>
    /// <param name="branch">The local branch.</param>
    /// <param name="remote">The remote name.</param>
    /// <param name="setUpstream"><see langword="true"/> to make the remote branch the one the local branch tracks.</param>
    /// <param name="forceWithLease"><see langword="true"/> to replace the remote branch, but only if nobody else has pushed to it since the last fetch.</param>
    /// <returns>A sequence that emits once when the push finishes.</returns>
    IObservable<RxVoid> Push(GitBranch branch, string remote, bool setUpstream, bool forceWithLease);

    /// <summary>Uploads a tag to a remote.</summary>
    /// <param name="tag">The tag.</param>
    /// <param name="remote">The remote name.</param>
    /// <returns>A sequence that emits once when the push finishes.</returns>
    IObservable<RxVoid> PushTag(GitTag tag, string remote);

    /// <summary>Compares a local branch with the remote branch it tracks.</summary>
    /// <param name="branch">The local branch.</param>
    /// <returns>A sequence that emits the comparison once.</returns>
    IObservable<GitTrackingStatus> GetTrackingStatus(GitBranch branch);
}

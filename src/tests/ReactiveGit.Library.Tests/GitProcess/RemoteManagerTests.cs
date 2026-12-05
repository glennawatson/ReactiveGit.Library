// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="RemoteManager"/>. A bare repository in a temporary folder stands in for the server.</summary>
public class RemoteManagerTests
{
    /// <summary>The remote name used by the tests.</summary>
    private const string Origin = "origin";

    /// <summary>A remote URL that is never contacted.</summary>
    private const string ExampleUrl = "https://example.com/repo.git";

    /// <summary>The file the first commit adds.</summary>
    private const string FirstFile = "a.txt";

    /// <summary>The file the second commit adds.</summary>
    private const string SecondFile = "b.txt";

    /// <summary>The remote-tracking branch for <c>main</c>.</summary>
    private const string UpstreamName = "origin/main";

    /// <summary>The branch every test repository starts on.</summary>
    private static readonly GitBranch Main = new("main", isRemote: false, isCheckedOut: true);

    /// <summary>Verifies that an added remote is listed with its URLs and that removing it removes it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddThenRemoveRemote_ListsThenForgetsRemote(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var remotes = new RemoteManager(repository.Process);

        _ = await remotes.AddRemote(Origin, ExampleUrl).LastAsync(cancellationToken);
        var added = await remotes.GetRemotes().CollectList().LastAsync(cancellationToken);
        _ = await remotes.RemoveRemote(Origin).LastAsync(cancellationToken);
        var removed = await remotes.GetRemotes().CollectList().LastAsync(cancellationToken);

        await Assert.That(added).Contains(new GitRemote(Origin, ExampleUrl, ExampleUrl));
        await Assert.That(removed).IsEmpty();
    }

    /// <summary>Verifies push, then tracking status, then fetch and pull from a second repository.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PushFetchPull_ThroughBareRemote_MovesCommits(CancellationToken cancellationToken)
    {
        var server = TemporaryGitRepository.CreateEmptyDirectory();
        try
        {
            await using var first = await TemporaryGitRepository.CreateAsync(cancellationToken);
            _ = await first.GitAsync(["init", "--bare", "--initial-branch=main", server], cancellationToken);
            _ = await first.CommitFileAsync(FirstFile, "a", "first", cancellationToken);
            var firstRemotes = new RemoteManager(first.Process);
            _ = await firstRemotes.AddRemote(Origin, server).LastAsync(cancellationToken);

            _ = await firstRemotes.Push(Main, Origin, setUpstream: true, forceWithLease: false).LastAsync(cancellationToken);
            var pushed = await firstRemotes.GetTrackingStatus(Main).LastAsync(cancellationToken);

            await using var second = await TemporaryGitRepository.CreateAsync(cancellationToken);
            var secondRemotes = new RemoteManager(second.Process);
            _ = await secondRemotes.AddRemote(Origin, server).LastAsync(cancellationToken);
            _ = await secondRemotes.Fetch(Origin, prune: true).LastAsync(cancellationToken);
            _ = await second.GitAsync(["checkout", "-B", "main", "--track", UpstreamName], cancellationToken);

            _ = await first.CommitFileAsync(SecondFile, "b", "second", cancellationToken);
            var ahead = await firstRemotes.GetTrackingStatus(Main).LastAsync(cancellationToken);
            _ = await firstRemotes.Push(Main, Origin, setUpstream: false, forceWithLease: false).LastAsync(cancellationToken);
            _ = await secondRemotes.Pull(rebase: false).LastAsync(cancellationToken);

            await Assert.That(pushed).IsEqualTo(new(UpstreamName, 0, 0));
            await Assert.That(ahead).IsEqualTo(new(UpstreamName, 1, 0));
            await Assert.That(File.Exists(Path.Combine(second.Path, SecondFile))).IsTrue();
        }
        finally
        {
            await TemporaryGitRepository.DeleteDirectoryAsync(server);
        }
    }

    /// <summary>Verifies that a branch with no upstream reports no tracked branch instead of failing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTrackingStatus_NoUpstream_ReportsNone(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FirstFile, "a", "first", cancellationToken);
        var remotes = new RemoteManager(repository.Process);

        var status = await remotes.GetTrackingStatus(Main).LastAsync(cancellationToken);

        await Assert.That(status).IsEqualTo(new(null, 0, 0));
    }
}

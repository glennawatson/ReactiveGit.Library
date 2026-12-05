// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="BranchManager"/> against a real repository.</summary>
public class BranchManagerTests
{
    /// <summary>The number of commits or branches several tests create.</summary>
    private const int Two = 2;

    /// <summary>The file written by the first commit.</summary>
    private const string FirstFile = "a.txt";

    /// <summary>The file written by the second commit.</summary>
    private const string SecondFile = "b.txt";

    /// <summary>The subject of the first commit.</summary>
    private const string FirstSubject = "first";

    /// <summary>The subject of the second commit.</summary>
    private const string SecondSubject = "second";

    /// <summary>The second branch name.</summary>
    private const string FeatureBranch = "feature";

    /// <summary>The git command that manages branches.</summary>
    private const string BranchCommand = "branch";

    /// <summary>The remote name.</summary>
    private const string Origin = "origin";

    /// <summary>The option that prints the checked-out branch name.</summary>
    private const string ShowCurrent = "--show-current";

    /// <summary>A topic branch name.</summary>
    private const string Topic = "topic";

    /// <summary>The name a topic branch is renamed to.</summary>
    private const string Renamed = "renamed";

    /// <summary>The main branch as checked out.</summary>
    private static readonly GitBranch Main = new("main", false, true);

    /// <summary>Verifies that the checked-out branch is read from git.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentBranch_NewRepository_IsMain(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var current = await branches.CurrentBranch.FirstAsync(cancellationToken);

        await Assert.That(current).IsEqualTo(Main);
    }

    /// <summary>Verifies that a detached HEAD is reported as <c>HEAD</c>.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentBranch_DetachedHead_IsHead(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var sha = await repository.CommitFileAsync(FirstFile, "a", FirstSubject, cancellationToken);
        _ = await repository.GitAsync(["checkout", "--detach", sha], cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var current = await branches.CurrentBranch.FirstAsync(cancellationToken);

        await Assert.That(current.FriendlyName).IsEqualTo("HEAD");
    }

    /// <summary>Verifies that local branches are listed with the checked-out one marked.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetLocalBranches_TwoBranches_MarksCheckedOut(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        _ = await repository.GitAsync([BranchCommand, FeatureBranch], cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var local = await branches.GetLocalBranches().CollectList().LastAsync(cancellationToken);

        await Assert.That(local).Count().IsEqualTo(Two);
        await Assert.That(local).Contains(static b => b.FriendlyName == "main" && b.IsCheckedOut);
        await Assert.That(local).Contains(static b => b.FriendlyName == FeatureBranch && !b.IsCheckedOut);
    }

    /// <summary>Verifies that commits come back newest first with every field parsed.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitsForBranch_TwoCommits_ParsesFieldsNewestFirst(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var first = await repository.CommitFileAsync(FirstFile, "a", "first: with a colon", cancellationToken);
        var second = await repository.CommitFileAsync(SecondFile, "b", SecondSubject, cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var commits = await branches.GetCommitsForBranch(null, 0, 0, GitLogOptions.None).CollectList().LastAsync(cancellationToken);

        await Assert.That(commits).Count().IsEqualTo(Two);
        await Assert.That(commits[0].Sha).IsEqualTo(second);
        await Assert.That(commits[1].Sha).IsEqualTo(first);
        await Assert.That(commits[0].MessageShort).IsEqualTo(SecondSubject);
        await Assert.That(commits[1].MessageShort).IsEqualTo("first: with a colon");
        await Assert.That(commits[0].Parents).IsEquivalentTo([first]);
        await Assert.That(commits[0].Author).IsEqualTo(new("Test User", "test@example.com"));
        await Assert.That(second).StartsWith(commits[0].ShaShort);
    }

    /// <summary>Verifies that skip and limit page through the history.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitsForBranch_SkipAndLimit_ReturnsPage(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var first = await repository.CommitFileAsync(FirstFile, "a", FirstSubject, cancellationToken);
        var second = await repository.CommitFileAsync(SecondFile, "b", SecondSubject, cancellationToken);
        _ = await repository.CommitFileAsync("c.txt", "c", "third", cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var commits = await branches.GetCommitsForBranch(Main, 1, Two, GitLogOptions.None).CollectList().LastAsync(cancellationToken);

        await Assert.That(commits).Count().IsEqualTo(Two);
        await Assert.That(commits[0].Sha).IsEqualTo(second);
        await Assert.That(commits[1].Sha).IsEqualTo(first);
    }

    /// <summary>Verifies that the commit count matches the history.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitCount_TwoCommits_ReturnsTwo(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        _ = await repository.CommitFileAsync(SecondFile, "b", SecondSubject, cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var count = await branches.GetCommitCount(Main).LastAsync(cancellationToken);

        await Assert.That(count).IsEqualTo(Two);
    }

    /// <summary>Verifies that the full message includes the body.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitMessageLong_CommitWithBody_ReturnsBody(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FirstFile, "a", "subject\n\nbody line", cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var commit = await branches.GetCommitsForBranch(null, 0, 1, GitLogOptions.None).FirstAsync(cancellationToken);

        var message = await commit.MessageLong.CollectList().LastAsync(cancellationToken);

        await Assert.That(string.Join('\n', message)).Contains("body line");
    }

    /// <summary>Verifies that the messages of commits after a parent are returned newest first.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitMessagesAfterParent_TwoLaterCommits_ReturnsBoth(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        _ = await repository.CommitFileAsync(SecondFile, "b", "later one", cancellationToken);
        _ = await repository.CommitFileAsync("c.txt", "c", "later two", cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var commits = await branches.GetCommitsForBranch(null, 0, 0, GitLogOptions.None).CollectList().LastAsync(cancellationToken);

        var messages = await branches.GetCommitMessagesAfterParent(commits[^1]).CollectList().LastAsync(cancellationToken);

        await Assert.That(messages).IsEquivalentTo(["later two", "later one"]);
    }

    /// <summary>Verifies that a changed tracked file makes the working tree dirty.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsWorkingDirectoryDirty_AfterEdit_IsTrue(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var dirtyBefore = await branches.IsWorkingDirectoryDirty().LastAsync(cancellationToken);
        await repository.WriteFileAsync(FirstFile, "changed", cancellationToken);
        var dirtyAfter = await branches.IsWorkingDirectoryDirty().LastAsync(cancellationToken);

        await Assert.That(dirtyBefore).IsFalse();
        await Assert.That(dirtyAfter).IsTrue();
    }

    /// <summary>Verifies that checking out a branch switches HEAD and notifies current branch subscribers.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckoutBranch_OtherBranch_SwitchesAndNotifies(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        _ = await repository.GitAsync([BranchCommand, FeatureBranch], cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var seen = branches.CurrentBranch.Take(Two).CollectList().LastAsync(cancellationToken);

        _ = await branches.CheckoutBranch(new(FeatureBranch, false, false), false).LastAsync(cancellationToken);
        var head = await repository.GitAsync([BranchCommand, ShowCurrent], cancellationToken);
        var notified = await seen;

        await Assert.That(head).IsEquivalentTo([FeatureBranch]);
        await Assert.That(notified[0].FriendlyName).IsEqualTo("main");
        await Assert.That(notified[1].FriendlyName).IsEqualTo(FeatureBranch);
    }

    /// <summary>Verifies that a branch with no upstream has no remote branch.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetRemoteBranch_NoUpstream_IsEmpty(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var remote = await branches.GetRemoteBranch(Main).CollectList().LastAsync(cancellationToken);

        await Assert.That(remote).IsEmpty();
    }

    /// <summary>Verifies that remote-tracking branches are listed and the symbolic HEAD is skipped.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetRemoteBranches_FetchedRemote_ListsTrackingBranches(CancellationToken cancellationToken)
    {
        await using var upstream = await CreateWithOneCommitAsync(cancellationToken);
        await using var clone = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await clone.GitAsync(["remote", "add", Origin, upstream.Path], cancellationToken);
        _ = await clone.GitAsync(["fetch", Origin], cancellationToken);
        _ = await clone.GitAsync(["remote", "set-head", Origin, "main"], cancellationToken);
        using var branches = new BranchManager(clone.Process);

        var remote = await branches.GetRemoteBranches().CollectList().LastAsync(cancellationToken);

        await Assert.That(remote).Count().IsEqualTo(1);
        await Assert.That(remote[0].FriendlyName).IsEqualTo("origin/main");
        await Assert.That(remote[0].IsRemote).IsTrue();
    }

    /// <summary>Verifies that a repository without conflicts reports none.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsMergeConflict_CleanRepository_IsFalse(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        using var branches = new BranchManager(repository.Process);

        await Assert.That(await branches.IsMergeConflict().LastAsync(cancellationToken)).IsFalse();
    }

    /// <summary>Verifies that creating a branch with checkout switches to it and publishes it as the current branch.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateBranch_WithCheckout_SwitchesAndPublishesBranch(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var current = new List<string>();
        using var subscription = branches.CurrentBranch.Subscribe(branch => current.Add(branch.FriendlyName));

        _ = await branches.CreateBranch(Topic, null, checkout: true).LastAsync(cancellationToken);
        var shown = await repository.GitAsync([BranchCommand, ShowCurrent], cancellationToken);

        await Assert.That(shown[0]).IsEqualTo(Topic);
        await Assert.That(current).Contains(Topic);
    }

    /// <summary>Verifies that a branch can be created at a commit without switching to it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateBranch_AtStartPointWithoutCheckout_PointsAtCommit(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        var first = await branchHeadAsync(repository, cancellationToken);
        _ = await repository.CommitFileAsync(SecondFile, "b", SecondSubject, cancellationToken);
        using var branches = new BranchManager(repository.Process);

        _ = await branches.CreateBranch("old", first, checkout: false).LastAsync(cancellationToken);
        var oldSha = await repository.GitAsync(["rev-parse", "old"], cancellationToken);
        var shown = await repository.GitAsync([BranchCommand, ShowCurrent], cancellationToken);

        await Assert.That(oldSha[0]).IsEqualTo(first.Sha);
        await Assert.That(shown[0]).IsEqualTo("main");

        static async Task<GitCommit> branchHeadAsync(TemporaryGitRepository repository, CancellationToken cancellationToken)
        {
            using var reader = new BranchManager(repository.Process);
            return await reader.GetCommitsForBranch(null, 0, 1, GitLogOptions.None).FirstAsync(cancellationToken);
        }
    }

    /// <summary>Verifies that a branch can be renamed and then deleted.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenameThenDelete_LocalBranch_RemovesBranch(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        _ = await repository.GitAsync([BranchCommand, Topic], cancellationToken);
        using var branches = new BranchManager(repository.Process);

        _ = await branches.RenameBranch(new(Topic, isRemote: false, isCheckedOut: false), Renamed).LastAsync(cancellationToken);
        var afterRename = await branches.GetLocalBranches().Map(static b => b.FriendlyName).CollectList().LastAsync(cancellationToken);
        _ = await branches.DeleteBranch(new(Renamed, isRemote: false, isCheckedOut: false), force: false).LastAsync(cancellationToken);
        var afterDelete = await branches.GetLocalBranches().Map(static b => b.FriendlyName).CollectList().LastAsync(cancellationToken);

        await Assert.That(afterRename).Contains(Renamed);
        await Assert.That(afterRename).DoesNotContain(Topic);
        await Assert.That(afterDelete).DoesNotContain(Renamed);
    }

    /// <summary>Verifies that the full graph lists commits from every branch, with their branch names.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitsForBranch_AllReferences_IncludesOtherBranchesAndNames(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithOneCommitAsync(cancellationToken);
        _ = await repository.GitAsync(["switch", "--create", "side"], cancellationToken);
        _ = await repository.CommitFileAsync("side.txt", "s", "side work", cancellationToken);
        _ = await repository.GitAsync(["switch", "main"], cancellationToken);
        _ = await repository.GitAsync(["tag", "v1"], cancellationToken);
        using var branches = new BranchManager(repository.Process);

        var commits = await branches.GetCommitsForBranch(null, 0, 0, GitLogOptions.AllReferences | GitLogOptions.TopologicalOrder | GitLogOptions.IncludeMerges)
            .CollectList()
            .LastAsync(cancellationToken);

        await Assert.That(commits.Count).IsEqualTo(Two);
        await Assert.That(commits[0].MessageShort).IsEqualTo("side work");
        await Assert.That(commits[0].References).IsEquivalentTo(["side"]);
        await Assert.That(commits[1].References).IsEquivalentTo(["HEAD -> main", "tag: v1"]);
    }

    /// <summary>Creates a repository with one commit on <c>main</c>.</summary>
    /// <param name="cancellationToken">Cancels the setup.</param>
    /// <returns>The repository.</returns>
    private static async Task<TemporaryGitRepository> CreateWithOneCommitAsync(CancellationToken cancellationToken)
    {
        var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FirstFile, "a", FirstSubject, cancellationToken);
        return repository;
    }
}

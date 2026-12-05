// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="RebaseManager"/>.</summary>
public class RebaseManagerTests
{
    /// <summary>The git command that changes branch.</summary>
    private const string SwitchCommand = "switch";

    /// <summary>The branch that is rebased.</summary>
    private const string FeatureBranch = "feature";

    /// <summary>The file both branches change in the conflict test.</summary>
    private const string SharedFile = "shared.txt";

    /// <summary>The file committed first in the simple tests.</summary>
    private const string BaseFile = "a.txt";

    /// <summary>The main branch.</summary>
    private static readonly GitBranch Main = new("main", false, false);

    /// <summary>Verifies that a rebase replays the branch on top of its parent without opening an editor.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rebase_DivergedBranch_ReplaysOnParent(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(BaseFile, "base", "base", cancellationToken);
        await CreateFeatureBranchAsync(repository, cancellationToken);
        _ = await repository.CommitFileAsync("feature.txt", FeatureBranch, "feature work", cancellationToken);
        _ = await repository.GitAsync([SwitchCommand, Main.FriendlyName], cancellationToken);
        var mainHead = await repository.CommitFileAsync("main.txt", "main", "main work", cancellationToken);
        _ = await repository.GitAsync([SwitchCommand, FeatureBranch], cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var rebase = new RebaseManager(repository.Process, branches);

        _ = await rebase.Rebase(Main).ToTask(cancellationToken);
        var parent = await repository.GitAsync(["rev-parse", "HEAD~1"], cancellationToken);

        await Assert.That(parent).IsEquivalentTo([mainHead]);
        await Assert.That(await rebase.IsRebaseInProgress().ToTask(cancellationToken)).IsFalse();
    }

    /// <summary>Verifies that a conflicting rebase stops in progress with conflicts, and abort ends it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rebase_Conflict_StopsInProgressUntilAborted(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(SharedFile, "base", "base", cancellationToken);
        await CreateFeatureBranchAsync(repository, cancellationToken);
        _ = await repository.CommitFileAsync(SharedFile, FeatureBranch, "feature change", cancellationToken);
        _ = await repository.GitAsync([SwitchCommand, Main.FriendlyName], cancellationToken);
        _ = await repository.CommitFileAsync(SharedFile, "main", "main change", cancellationToken);
        _ = await repository.GitAsync([SwitchCommand, FeatureBranch], cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var rebase = new RebaseManager(repository.Process, branches);

        await Assert.That(async () => await rebase.Rebase(Main).ToTask(cancellationToken)).Throws<GitProcessException>();
        var inProgress = await rebase.IsRebaseInProgress().ToTask(cancellationToken);
        var conflicts = await rebase.HasConflicts().ToTask(cancellationToken);
        _ = await rebase.Abort().ToTask(cancellationToken);
        var afterAbort = await rebase.IsRebaseInProgress().ToTask(cancellationToken);

        await Assert.That(inProgress).IsTrue();
        await Assert.That(conflicts).IsTrue();
        await Assert.That(afterAbort).IsFalse();
    }

    /// <summary>Verifies that a rebase refuses to start when the working tree has changes.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rebase_DirtyWorkingTree_Fails(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(BaseFile, "a", "base", cancellationToken);
        await CreateFeatureBranchAsync(repository, cancellationToken);
        await repository.WriteFileAsync(BaseFile, "uncommitted", cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var rebase = new RebaseManager(repository.Process, branches);

        await Assert.That(async () => await rebase.Rebase(Main).ToTask(cancellationToken)).ThrowsException();
    }

    /// <summary>Verifies that squashing replaces every commit after the start commit with one commit.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Squash_ThreeCommits_LeavesStartAndOneSquashed(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(BaseFile, "a", "start", cancellationToken);
        _ = await repository.CommitFileAsync("b.txt", "b", "two", cancellationToken);
        _ = await repository.CommitFileAsync("c.txt", "c", "three", cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var rebase = new RebaseManager(repository.Process, branches);
        var history = await branches.GetCommitsForBranch(null, 0, 0, GitLogOptions.None).ToList().ToTask(cancellationToken);

        _ = await rebase.Squash("squashed", history[^1]).ToTask(cancellationToken);
        var subjects = await repository.GitAsync(["log", "--format=%s"], cancellationToken);
        var files = await repository.GitAsync(["ls-files"], cancellationToken);

        await Assert.That(subjects).IsEquivalentTo(["squashed", "start"]);
        await Assert.That(files).IsEquivalentTo([BaseFile, "b.txt", "c.txt"]);
    }

    /// <summary>Creates the feature branch at HEAD and switches to it.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>A task that completes when the branch is checked out.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Task<IList<string>> CreateFeatureBranchAsync(TemporaryGitRepository repository, CancellationToken cancellationToken) =>
        repository.GitAsync([SwitchCommand, "--create", FeatureBranch], cancellationToken);
}

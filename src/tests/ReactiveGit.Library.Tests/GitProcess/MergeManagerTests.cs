// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="MergeManager"/>.</summary>
public class MergeManagerTests
{
    /// <summary>The shared file the branches change.</summary>
    private const string SharedFile = "shared.txt";

    /// <summary>The content and subject of the base commit.</summary>
    private const string BaseText = "base";

    /// <summary>The feature branch name.</summary>
    private const string Feature = "feature";

    /// <summary>The main branch name.</summary>
    private const string Main = "main";

    /// <summary>The git command that changes branch.</summary>
    private const string SwitchCommand = "switch";

    /// <summary>The file that the cherry-picked commit adds.</summary>
    private const string PickedFile = "picked.txt";

    /// <summary>The number of parents of a merge commit.</summary>
    private const int MergeParents = 2;

    /// <summary>The feature branch.</summary>
    private static readonly GitBranch FeatureBranch = new(Feature, isRemote: false, isCheckedOut: false);

    /// <summary>Verifies that a no-fast-forward merge makes a merge commit with two parents.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Merge_NoFastForward_CreatesMergeCommit(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithFeatureAsync("feature.txt", cancellationToken);
        var merges = new MergeManager(repository.Process);

        _ = await merges.Merge(FeatureBranch, noFastForward: true).LastAsync(cancellationToken);
        var parents = await repository.GitAsync(["log", "-1", "--format=%P"], cancellationToken);

        await Assert.That(parents[0].Split(' ').Length).IsEqualTo(MergeParents);
    }

    /// <summary>Verifies that a conflicting merge fails, reports a merge in progress, and can be abandoned.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Merge_Conflict_FailsThenAborts(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithFeatureAsync(SharedFile, cancellationToken);
        _ = await repository.CommitFileAsync(SharedFile, "main\n", "main change", cancellationToken);
        var merges = new MergeManager(repository.Process);

        await Assert.That(async () => await merges.Merge(FeatureBranch, noFastForward: false).LastAsync(cancellationToken)).Throws<GitProcessException>();
        var inProgress = await merges.IsMergeInProgress().LastAsync(cancellationToken);
        _ = await merges.AbortMerge().LastAsync(cancellationToken);
        var afterAbort = await merges.IsMergeInProgress().LastAsync(cancellationToken);

        await Assert.That(inProgress).IsTrue();
        await Assert.That(afterAbort).IsFalse();
    }

    /// <summary>Verifies that a cherry-pick copies a commit, and that a revert undoes it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CherryPickThenRevert_FeatureCommit_CopiesThenUndoes(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithFeatureAsync(PickedFile, cancellationToken);
        var featureSha = await repository.GitAsync(["rev-parse", Feature], cancellationToken);
        var merges = new MergeManager(repository.Process);

        _ = await merges.CherryPick(new CommitId(featureSha[0])).LastAsync(cancellationToken);
        var picked = File.Exists(Path.Combine(repository.Path, PickedFile));
        var head = await repository.GitAsync(["rev-parse", "HEAD"], cancellationToken);
        _ = await merges.Revert(new CommitId(head[0])).LastAsync(cancellationToken);

        await Assert.That(picked).IsTrue();
        await Assert.That(File.Exists(Path.Combine(repository.Path, PickedFile))).IsFalse();
    }

    /// <summary>Creates a repository with a base commit on <c>main</c> and a feature branch that changes one file.</summary>
    /// <param name="featureFile">The file the feature commit writes.</param>
    /// <param name="cancellationToken">Cancels the setup.</param>
    /// <returns>The repository, with <c>main</c> checked out.</returns>
    private static async Task<TemporaryGitRepository> CreateWithFeatureAsync(string featureFile, CancellationToken cancellationToken)
    {
        var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(SharedFile, $"{BaseText}\n", BaseText, cancellationToken);
        _ = await repository.GitAsync([SwitchCommand, "--create", Feature], cancellationToken);
        _ = await repository.CommitFileAsync(featureFile, "feature\n", "feature change", cancellationToken);
        _ = await repository.GitAsync([SwitchCommand, Main], cancellationToken);
        return repository;
    }

    /// <summary>A commit known only by its SHA.</summary>
    /// <param name="Sha">The full SHA.</param>
    private sealed record CommitId(string Sha) : IGitIdObject
    {
        /// <inheritdoc/>
        public string ShaShort => Sha;
    }
}

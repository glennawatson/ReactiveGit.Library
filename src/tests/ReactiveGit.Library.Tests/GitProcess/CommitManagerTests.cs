// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="CommitManager"/>.</summary>
public class CommitManagerTests
{
    /// <summary>The file staged before each commit.</summary>
    private const string StagedFile = "a.txt";

    /// <summary>A file staged after the first commit.</summary>
    private const string SecondFile = "b.txt";

    /// <summary>Verifies that a multi-line message and explicit identities are recorded.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_WithAuthorAndCommitter_RecordsBoth(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        await repository.WriteFileAsync(StagedFile, "a", cancellationToken);
        _ = await repository.GitAsync(["add", StagedFile], cancellationToken);
        var commits = new CommitManager(repository.Process);

        _ = await commits.Create("subject \"quoted\"\n\nbody", new("Author Name", "author@example.com"), new("Committer Name", "committer@example.com"))
            .LastAsync(cancellationToken);
        var log = await repository.GitAsync(["log", "-1", "--format=%an|%ae|%cn|%ce|%s|%b"], cancellationToken);

        await Assert.That(log[0]).IsEqualTo("Author Name|author@example.com|Committer Name|committer@example.com|subject \"quoted\"|body");
    }

    /// <summary>Verifies that leaving the identities out uses the repository configuration.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_WithoutIdentities_UsesConfiguredUser(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        await repository.WriteFileAsync(StagedFile, "a", cancellationToken);
        _ = await repository.GitAsync(["add", StagedFile], cancellationToken);
        var commits = new CommitManager(repository.Process);

        _ = await commits.Create("message", null, null).LastAsync(cancellationToken);
        var log = await repository.GitAsync(["log", "-1", "--format=%an|%ae"], cancellationToken);

        await Assert.That(log[0]).IsEqualTo("Test User|test@example.com");
    }

    /// <summary>Verifies that a commit with nothing staged fails.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_NothingStaged_Fails(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var commits = new CommitManager(repository.Process);
        GitUserDetails? nobody = null;

        await Assert.That(async () => await commits.Create("message", nobody, nobody).LastAsync(cancellationToken))
            .Throws<ReactiveGit.Library.Core.Exceptions.GitProcessException>();
    }

    /// <summary>Verifies that amending replaces the last commit's message and adds the staged change to it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Amend_StagedChange_ReplacesLastCommit(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(StagedFile, "a", "original", cancellationToken);
        await repository.WriteFileAsync(SecondFile, "b", cancellationToken);
        _ = await repository.GitAsync(["add", SecondFile], cancellationToken);
        var commits = new CommitManager(repository.Process);

        _ = await commits.Amend("amended\n\nbody").LastAsync(cancellationToken);
        var count = await repository.GitAsync(["rev-list", "--count", "HEAD"], cancellationToken);
        var files = await repository.GitAsync(["show", "--format=", "--name-only", "HEAD"], cancellationToken);
        var message = await commits.GetLastMessage().LastAsync(cancellationToken);

        await Assert.That(count[0]).IsEqualTo("1");
        await Assert.That(files).Contains(SecondFile);
        await Assert.That(message).IsEqualTo("amended\n\nbody");
    }

    /// <summary>Verifies that an empty repository has no last message instead of failing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetLastMessage_NoCommits_CompletesEmpty(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var commits = new CommitManager(repository.Process);

        var messages = await commits.GetLastMessage().CollectList().LastAsync(cancellationToken);

        await Assert.That(messages).IsEmpty();
    }
}

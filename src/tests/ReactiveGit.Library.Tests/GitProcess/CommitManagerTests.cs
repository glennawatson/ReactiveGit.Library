// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="CommitManager"/>.</summary>
public class CommitManagerTests
{
    /// <summary>The file staged before each commit.</summary>
    private const string StagedFile = "a.txt";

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
            .ToTask(cancellationToken);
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

        _ = await commits.Create("message", null, null).ToTask(cancellationToken);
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

        await Assert.That(async () => await commits.Create("message", nobody, nobody).ToTask(cancellationToken))
            .Throws<ReactiveGit.Library.Core.Exceptions.GitProcessException>();
    }
}

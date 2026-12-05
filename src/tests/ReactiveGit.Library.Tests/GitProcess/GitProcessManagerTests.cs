// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="GitProcessManager"/>.</summary>
public class GitProcessManagerTests
{
    /// <summary>The argument that prints git's version.</summary>
    private const string VersionArgument = "--version";

    /// <summary>Verifies that git's standard output lines are emitted.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_Version_EmitsVersionLine(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);

        var lines = await repository.GitAsync([VersionArgument], cancellationToken);

        await Assert.That(lines[0]).StartsWith("git version");
    }

    /// <summary>Verifies that a failing command reports its exit code and output once, without also completing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_CommandFails_ThrowsGitProcessExceptionWithExitCode(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);

        var exception = await Assert.That(async () => await repository.GitAsync(["rev-parse", "--verify", "no-such-ref"], cancellationToken))
            .Throws<GitProcessException>();

        await Assert.That(exception!.ExitCode).IsNotNull().And.IsNotEqualTo(0);
        await Assert.That(exception.ProcessOutput).IsNotNull();
    }

    /// <summary>Verifies that standard input reaches git.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_WithStandardInput_GitReadsInput(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);

        var lines = await repository.Process
            .RunGit(["hash-object", "--stdin"], GitRunOptions.Default with { StandardInput = "hello\n" })
            .ToList()
            .LastAsync(cancellationToken);

        // The blob hash of "hello\n" is fixed by git's object format.
        await Assert.That(lines).IsEquivalentTo(["ce013625030ba8dba906f756967f9e9ca394464a"]);
    }

    /// <summary>Verifies that arguments with spaces and quotes are passed to git unchanged.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_ArgumentWithSpacesAndQuotes_PassedUnchanged(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        const string message = "a \"quoted\" message with spaces";

        _ = await repository.CommitFileAsync("file.txt", "content", message, cancellationToken);
        var subject = await repository.GitAsync(["log", "-1", "--format=%s"], cancellationToken);

        await Assert.That(subject).IsEquivalentTo([message]);
    }

    /// <summary>Verifies that a shown command publishes the command and its output.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_Shown_PublishesCommandToGitOutput(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var published = new List<string>();
        using var subscription = repository.Process.GitOutput.Subscribe(published.Add);

        _ = await repository.Process.RunGit([VersionArgument], GitRunOptions.Shown).CollectList().LastAsync(cancellationToken);

        await Assert.That(published).Contains(static line => line.StartsWith("execute: git ", StringComparison.Ordinal));
        await Assert.That(published).Contains(static line => line.StartsWith("git version", StringComparison.Ordinal));
    }

    /// <summary>Verifies that a command not marked as shown publishes nothing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_NotShown_PublishesNothing(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var published = new List<string>();
        using var subscription = repository.Process.GitOutput.Subscribe(published.Add);

        _ = await repository.GitAsync([VersionArgument], cancellationToken);

        await Assert.That(published).IsEmpty();
    }

    /// <summary>Verifies that a command that can change the repository signals an update before its own sequence completes.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_ChangingCommandFinishes_SignalsGitUpdatedBeforeCompleting(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var updates = 0;
        using var subscription = repository.Process.GitUpdated.Subscribe(_ => updates++);
        var updatesAtCompletion = -1;

        _ = await repository.Process.RunGit(["tag", "--list"], GitRunOptions.Shown)
            .Finally(() => updatesAtCompletion = updates)
            .CollectList()
            .LastAsync(cancellationToken);

        await Assert.That(updates).IsEqualTo(1);
        await Assert.That(updatesAtCompletion).IsEqualTo(1);
    }

    /// <summary>Verifies that a read-only command does not signal an update, so views that reload on updates do not loop.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_ReadOnlyCommand_DoesNotSignalGitUpdated(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var updates = 0;
        using var subscription = repository.Process.GitUpdated.Subscribe(_ => updates++);

        _ = await repository.GitAsync(["status"], cancellationToken);

        await Assert.That(updates).IsEqualTo(0);
    }

    /// <summary>Verifies that a missing git executable fails the command.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunGit_GitExecutableMissing_Fails(CancellationToken cancellationToken)
    {
        var directory = TemporaryGitRepository.CreateEmptyDirectory();
        try
        {
            using var manager = new GitProcessManager(directory, Path.Combine(directory, "missing-git"));

            await Assert.That(async () => await manager.RunGit([VersionArgument]).CollectList().LastAsync(cancellationToken)).ThrowsException();
        }
        finally
        {
            await TemporaryGitRepository.DeleteDirectoryAsync(directory);
        }
    }
}

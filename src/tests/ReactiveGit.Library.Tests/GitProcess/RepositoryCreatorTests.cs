// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.GitProcess.Managers;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="RepositoryCreator"/>.</summary>
public class RepositoryCreatorTests
{
    /// <summary>Verifies that an empty directory becomes a git repository.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateRepository_EmptyDirectory_InitialisesRepository(CancellationToken cancellationToken)
    {
        var directory = TemporaryGitRepository.CreateEmptyDirectory();
        GitProcessManager? manager = null;
        try
        {
            var creator = new RepositoryCreator(path => manager = new(path));

            _ = await creator.CreateRepository(directory).ToTask(cancellationToken);

            await Assert.That(Directory.Exists(Path.Combine(directory, ".git"))).IsTrue();
        }
        finally
        {
            manager?.Dispose();
            await TemporaryGitRepository.DeleteDirectoryAsync(directory);
        }
    }

    /// <summary>Verifies that a directory with files is refused.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateRepository_DirectoryWithFiles_Fails(CancellationToken cancellationToken)
    {
        var directory = TemporaryGitRepository.CreateEmptyDirectory();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "existing.txt"), "x", cancellationToken);
            var creator = new RepositoryCreator(static path => new GitProcessManager(path));

            await Assert.That(async () => await creator.CreateRepository(directory).ToTask(cancellationToken)).ThrowsException();
            await Assert.That(Directory.Exists(Path.Combine(directory, ".git"))).IsFalse();
        }
        finally
        {
            await TemporaryGitRepository.DeleteDirectoryAsync(directory);
        }
    }

    /// <summary>Verifies that a directory that does not exist is refused.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateRepository_MissingDirectory_Fails(CancellationToken cancellationToken)
    {
        var directory = Path.Combine(Path.GetTempPath(), "reactivegit-tests", Guid.NewGuid().ToString("N"));
        var creator = new RepositoryCreator(static path => new GitProcessManager(path));

        await Assert.That(async () => await creator.CreateRepository(directory).ToTask(cancellationToken)).ThrowsException();
    }
}

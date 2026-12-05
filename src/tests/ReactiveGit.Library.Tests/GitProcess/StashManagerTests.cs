// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="StashManager"/>.</summary>
public class StashManagerTests
{
    /// <summary>The tracked file name.</summary>
    private const string FileName = "a.txt";

    /// <summary>The stash message used by the tests.</summary>
    private const string Message = "work in progress";

    /// <summary>Verifies that saving a stash cleans the file and lists the stash with its message.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Save_ModifiedFile_CleansAndListsStash(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithChangeAsync(cancellationToken);
        var stashes = new StashManager(repository.Process);

        _ = await stashes.Save(Message, includeUntracked: false).LastAsync(cancellationToken);
        var list = await stashes.GetStashes().CollectList().LastAsync(cancellationToken);

        await Assert.That(list.Count).IsEqualTo(1);
        await Assert.That(list[0].Name).IsEqualTo("stash@{0}");
        await Assert.That(list[0].Message).Contains(Message);
        await Assert.That(await ReadFileAsync(repository, cancellationToken)).IsEqualTo("one\n");
    }

    /// <summary>Verifies that popping a stash brings the change back and deletes the stash.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pop_SavedStash_RestoresChangeAndDeletesStash(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithChangeAsync(cancellationToken);
        var stashes = new StashManager(repository.Process);
        _ = await stashes.Save(Message, includeUntracked: false).LastAsync(cancellationToken);
        var stash = await stashes.GetStashes().FirstAsync(cancellationToken);

        _ = await stashes.Pop(stash).LastAsync(cancellationToken);
        var list = await stashes.GetStashes().CollectList().LastAsync(cancellationToken);

        await Assert.That(list).IsEmpty();
        await Assert.That(await ReadFileAsync(repository, cancellationToken)).IsEqualTo("two\n");
    }

    /// <summary>Verifies that applying keeps the stash, and dropping then deletes it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplyThenDrop_SavedStash_KeepsThenDeletes(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithChangeAsync(cancellationToken);
        var stashes = new StashManager(repository.Process);
        _ = await stashes.Save(null, includeUntracked: false).LastAsync(cancellationToken);
        var stash = await stashes.GetStashes().FirstAsync(cancellationToken);

        _ = await stashes.Apply(stash).LastAsync(cancellationToken);
        var afterApply = await stashes.GetStashes().CollectList().LastAsync(cancellationToken);
        _ = await stashes.Drop(stash).LastAsync(cancellationToken);
        var afterDrop = await stashes.GetStashes().CollectList().LastAsync(cancellationToken);

        await Assert.That(afterApply.Count).IsEqualTo(1);
        await Assert.That(afterDrop).IsEmpty();
        await Assert.That(await ReadFileAsync(repository, cancellationToken)).IsEqualTo("two\n");
    }

    /// <summary>Creates a repository with one commit and an unstaged change to <see cref="FileName"/>.</summary>
    /// <param name="cancellationToken">Cancels the setup.</param>
    /// <returns>The repository.</returns>
    private static async Task<TemporaryGitRepository> CreateWithChangeAsync(CancellationToken cancellationToken)
    {
        var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FileName, "one\n", "first", cancellationToken);
        await repository.WriteFileAsync(FileName, "two\n", cancellationToken);
        return repository;
    }

    /// <summary>Reads <see cref="FileName"/>.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The file content.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Task<string> ReadFileAsync(TemporaryGitRepository repository, CancellationToken cancellationToken) =>
        File.ReadAllTextAsync(Path.Combine(repository.Path, FileName), cancellationToken);
}

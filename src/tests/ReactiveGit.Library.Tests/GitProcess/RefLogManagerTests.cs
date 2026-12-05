// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.GitProcess.Managers;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="RefLogManager"/>.</summary>
public class RefLogManagerTests
{
    /// <summary>The number of reflog entries after two commits.</summary>
    private const int EntriesAfterTwoCommits = 2;

    /// <summary>Verifies that reflog entries come back newest first with the action, message and entry date.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetRefLog_TwoCommits_ParsesEntries(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var before = TimeProvider.System.GetUtcNow().AddMinutes(-1);
        var first = await repository.CommitFileAsync("a.txt", "a", "first", cancellationToken);
        var second = await repository.CommitFileAsync("b.txt", "b", "second: detail", cancellationToken);
        var refLog = new RefLogManager(repository.Process);

        var entries = await refLog.GetRefLog(new("main", false, true)).ToList().ToTask(cancellationToken);

        await Assert.That(entries).Count().IsEqualTo(EntriesAfterTwoCommits);
        await Assert.That(entries[0].Sha).IsEqualTo(second);
        await Assert.That(entries[1].Sha).IsEqualTo(first);
        await Assert.That(entries[0].Action).IsEqualTo("commit");
        await Assert.That(entries[0].MessageShort).IsEqualTo("second: detail");
        await Assert.That(entries[1].Action).IsEqualTo("commit (initial)");
        await Assert.That(entries[0].DateTime).IsGreaterThan(before);
    }
}

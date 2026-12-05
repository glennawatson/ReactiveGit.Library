// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.GitProcess.Managers;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="TagManager"/>.</summary>
public class TagManagerTests
{
    /// <summary>The annotated tag message.</summary>
    private const string AnnotatedMessage = "Release two";

    /// <summary>Verifies that lightweight and annotated tags are listed with a date.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTags_LightweightAndAnnotated_ListsBothWithDates(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync("a.txt", "a", "first", cancellationToken);
        _ = await repository.GitAsync(["tag", "v1"], cancellationToken);
        _ = await repository.GitAsync(["tag", "--annotate", "v2", "--message", AnnotatedMessage], cancellationToken);
        var tags = new TagManager(repository.Process);

        var list = await tags.GetTags().ToList().ToTask(cancellationToken);

        await Assert.That(list).Contains(static t => t.Name == "v1");
        await Assert.That(list).Contains(static t => t.Name == "v2");
        foreach (var tag in list)
        {
            await Assert.That(tag.DateTime).IsNotEqualTo(default(DateTimeOffset));
            await Assert.That(tag.Sha).StartsWith(tag.ShaShort);
        }
    }

    /// <summary>Verifies that an annotated tag's message is read.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetMessage_AnnotatedTag_ReturnsMessage(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync("a.txt", "a", "first", cancellationToken);
        _ = await repository.GitAsync(["tag", "--annotate", "v2", "--message", AnnotatedMessage], cancellationToken);
        var tags = new TagManager(repository.Process);
        var tag = await tags.GetTags().FirstAsync().ToTask(cancellationToken);

        var message = await tag.Message.ToList().ToTask(cancellationToken);

        await Assert.That(string.Join('\n', message)).Contains(AnnotatedMessage);
    }
}

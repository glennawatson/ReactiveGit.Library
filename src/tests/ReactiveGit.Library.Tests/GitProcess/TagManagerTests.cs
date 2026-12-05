// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="TagManager"/>.</summary>
public class TagManagerTests
{
    /// <summary>The annotated tag message.</summary>
    private const string AnnotatedMessage = "Release two";

    /// <summary>The file the first commit adds.</summary>
    private const string FileName = "a.txt";

    /// <summary>The first commit's subject.</summary>
    private const string FirstSubject = "first";

    /// <summary>Verifies that lightweight and annotated tags are listed with a date.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTags_LightweightAndAnnotated_ListsBothWithDates(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FileName, "a", FirstSubject, cancellationToken);
        _ = await repository.GitAsync(["tag", "v1"], cancellationToken);
        _ = await repository.GitAsync(["tag", "--annotate", "v2", "--message", AnnotatedMessage], cancellationToken);
        var tags = new TagManager(repository.Process);

        var list = await tags.GetTags().CollectList().LastAsync(cancellationToken);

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
        _ = await repository.CommitFileAsync(FileName, "a", FirstSubject, cancellationToken);
        _ = await repository.GitAsync(["tag", "--annotate", "v2", "--message", AnnotatedMessage], cancellationToken);
        var tags = new TagManager(repository.Process);
        var tag = await tags.GetTags().FirstAsync(cancellationToken);

        var message = await tag.Message.CollectList().LastAsync(cancellationToken);

        await Assert.That(string.Join('\n', message)).Contains(AnnotatedMessage);
    }

    /// <summary>Verifies that an annotated tag is created with its message and then deleted.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateThenDeleteTag_Annotated_CreatesThenRemoves(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FileName, "a", FirstSubject, cancellationToken);
        var tags = new TagManager(repository.Process);

        _ = await tags.CreateTag("v3", null, AnnotatedMessage).LastAsync(cancellationToken);
        var created = await tags.GetTags().FirstAsync(cancellationToken);
        var message = await tags.GetMessage(created).LastAsync(cancellationToken);
        var type = await repository.GitAsync(["cat-file", "-t", "v3"], cancellationToken);
        _ = await tags.DeleteTag(created).LastAsync(cancellationToken);
        var remaining = await tags.GetTags().CollectList().LastAsync(cancellationToken);

        await Assert.That(created.Name).IsEqualTo("v3");
        await Assert.That(message).IsEqualTo(AnnotatedMessage);
        await Assert.That(type[0]).IsEqualTo("tag");
        await Assert.That(remaining).IsEmpty();
    }
}

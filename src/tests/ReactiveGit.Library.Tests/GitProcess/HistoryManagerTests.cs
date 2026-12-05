// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="HistoryManager"/>.</summary>
public class HistoryManagerTests
{
    /// <summary>The file the tests change.</summary>
    private const string FileName = "notes.txt";

    /// <summary>The first commit's subject.</summary>
    private const string FirstSubject = "first";

    /// <summary>The second commit's subject.</summary>
    private const string SecondSubject = "second";

    /// <summary>The number of lines in the blamed file.</summary>
    private const int BlamedLines = 2;

    /// <summary>Verifies that the changed files of a commit include an added file and a modified file.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetChangedFiles_Commit_ListsAddedAndModified(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FileName, "one\n", FirstSubject, cancellationToken);
        await repository.WriteFileAsync(FileName, "two\n", cancellationToken);
        await repository.WriteFileAsync("other.txt", "other\n", cancellationToken);
        _ = await repository.GitAsync(["add", "--all"], cancellationToken);
        _ = await repository.GitAsync(["commit", "--message", SecondSubject], cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var head = await HeadAsync(branches, cancellationToken);
        var history = new HistoryManager(repository.Process, branches);

        var files = await history.GetChangedFiles(head).CollectList().LastAsync(cancellationToken);

        await Assert.That(files).Contains(new GitChangedFile(FileName, null, GitFileState.Modified));
        await Assert.That(files).Contains(new GitChangedFile("other.txt", null, GitFileState.Added));
    }

    /// <summary>Verifies that the first commit, which has no parent, still shows its diff.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetCommitDiff_RootCommit_ShowsAddedLines(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FileName, "hello\n", FirstSubject, cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var head = await HeadAsync(branches, cancellationToken);
        var history = new HistoryManager(repository.Process, branches);

        var diff = await history.GetCommitDiff(head, FileName).CollectList().LastAsync(cancellationToken);

        await Assert.That(diff).Contains("+hello");
    }

    /// <summary>Verifies that file history follows a file across a rename.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetFileHistory_RenamedFile_FollowsRename(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(FileName, "a body long enough for rename detection\n", "create", cancellationToken);
        _ = await repository.GitAsync(["mv", FileName, "renamed.txt"], cancellationToken);
        _ = await repository.GitAsync(["commit", "--message", "rename"], cancellationToken);
        _ = await repository.CommitFileAsync("unrelated.txt", "x\n", "unrelated", cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var history = new HistoryManager(repository.Process, branches);

        var subjects = await history.GetFileHistory("renamed.txt", 0).Map(static c => c.MessageShort).CollectList().LastAsync(cancellationToken);

        await Assert.That(subjects).IsEquivalentTo(["rename", "create"]);
    }

    /// <summary>Verifies that blame gives each line the commit that last changed it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Blame_TwoCommits_AttributesEachLine(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        var first = await repository.CommitFileAsync(FileName, "one\ntwo\n", FirstSubject, cancellationToken);
        var second = await repository.CommitFileAsync(FileName, "one\nchanged\n", SecondSubject, cancellationToken);
        using var branches = new BranchManager(repository.Process);
        var history = new HistoryManager(repository.Process, branches);

        var lines = await history.Blame(FileName, null).CollectList().LastAsync(cancellationToken);

        await Assert.That(lines.Count).IsEqualTo(BlamedLines);
        await Assert.That(lines[0].Sha).IsEqualTo(first);
        await Assert.That(lines[0].Content).IsEqualTo("one");
        await Assert.That(lines[1].Sha).IsEqualTo(second);
        await Assert.That(lines[1].Summary).IsEqualTo(SecondSubject);
        await Assert.That(lines[1].Author).IsEqualTo("Test User");
        await Assert.That(lines[1].LineNumber).IsEqualTo(BlamedLines);
    }

    /// <summary>Reads the commit at <c>HEAD</c>.</summary>
    /// <param name="branches">The branch manager.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The commit.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Task<GitCommit> HeadAsync(BranchManager branches, CancellationToken cancellationToken) =>
        branches.GetCommitsForBranch(null, 0, 1, GitLogOptions.None).FirstAsync(cancellationToken);
}

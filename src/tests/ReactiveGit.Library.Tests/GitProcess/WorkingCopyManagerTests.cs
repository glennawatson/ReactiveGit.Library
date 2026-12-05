// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="WorkingCopyManager"/>.</summary>
public class WorkingCopyManagerTests
{
    /// <summary>A tracked file name.</summary>
    private const string TrackedFile = "tracked.txt";

    /// <summary>An untracked file name with a space.</summary>
    private const string NewFile = "new file.txt";

    /// <summary>A file that is staged as new.</summary>
    private const string StagedFile = "staged.txt";

    /// <summary>The first commit's subject.</summary>
    private const string FirstSubject = "first";

    /// <summary>The first version of the tracked file.</summary>
    private const string FirstContent = "one\n";

    /// <summary>The changed version of the tracked file.</summary>
    private const string ChangedContent = "two\n";

    /// <summary>The number of lines in the file whose hunks are staged one at a time.</summary>
    private const int HunkFileLines = 20;

    /// <summary>Verifies that status reports modified, untracked and staged files with their states.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatus_MixedChanges_ReportsEachState(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithChangeAsync(cancellationToken);
        await repository.WriteFileAsync(NewFile, "new\n", cancellationToken);
        await repository.WriteFileAsync(StagedFile, "staged\n", cancellationToken);
        _ = await repository.GitAsync(["add", StagedFile], cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);

        var status = await workingCopy.GetStatus().CollectList().LastAsync(cancellationToken);

        await Assert.That(status).Contains(new GitFileStatus(TrackedFile, null, GitFileState.Unmodified, GitFileState.Modified));
        await Assert.That(status).Contains(new GitFileStatus(NewFile, null, GitFileState.Untracked, GitFileState.Untracked));
        await Assert.That(status).Contains(new GitFileStatus(StagedFile, null, GitFileState.Added, GitFileState.Unmodified));
    }

    /// <summary>Verifies that a path git quotes is read back as written.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatus_QuotedPath_ReturnsUnquotedPath(CancellationToken cancellationToken)
    {
        // Windows file names cannot hold a double quote, so non-ASCII text stands in for it there.
        var name = OperatingSystem.IsWindows() ? "résumé ü.txt" : "say \"hi\" ü.txt";
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        await repository.WriteFileAsync(name, "x\n", cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);

        var status = await workingCopy.GetStatus().FirstAsync(cancellationToken);

        await Assert.That(status.Path).IsEqualTo(name);
    }

    /// <summary>Verifies that a staged rename is reported with its original path.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetStatus_StagedRename_ReportsOriginalPath(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(TrackedFile, "content that is long enough to match\n", FirstSubject, cancellationToken);
        _ = await repository.GitAsync(["mv", TrackedFile, "moved.txt"], cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);

        var status = await workingCopy.GetStatus().FirstAsync(cancellationToken);

        await Assert.That(status).IsEqualTo(new("moved.txt", TrackedFile, GitFileState.Renamed, GitFileState.Unmodified));
    }

    /// <summary>Verifies that staging and unstaging move a file in and out of the staging area.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StageThenUnstage_ModifiedFile_MovesBetweenAreas(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithChangeAsync(cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);

        _ = await workingCopy.Stage([TrackedFile]).LastAsync(cancellationToken);
        var staged = await workingCopy.GetStatus().FirstAsync(cancellationToken);
        _ = await workingCopy.Unstage([TrackedFile]).LastAsync(cancellationToken);
        var unstaged = await workingCopy.GetStatus().FirstAsync(cancellationToken);

        await Assert.That(staged.IsStaged).IsTrue();
        await Assert.That(staged.IsUnstaged).IsFalse();
        await Assert.That(unstaged.IsStaged).IsFalse();
        await Assert.That(unstaged.IsUnstaged).IsTrue();
    }

    /// <summary>Verifies that unstaging works before the first commit, when there is nothing to restore from.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unstage_BeforeFirstCommit_LeavesFileUntracked(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        await repository.WriteFileAsync(NewFile, "x\n", cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);
        _ = await workingCopy.StageAll().LastAsync(cancellationToken);

        _ = await workingCopy.Unstage([NewFile]).LastAsync(cancellationToken);
        var status = await workingCopy.GetStatus().FirstAsync(cancellationToken);

        await Assert.That(status.UnstagedState).IsEqualTo(GitFileState.Untracked);
    }

    /// <summary>Verifies that discarding restores a tracked file and deletes an untracked one.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Discard_TrackedAndUntracked_CleansBoth(CancellationToken cancellationToken)
    {
        await using var repository = await CreateWithChangeAsync(cancellationToken);
        await repository.WriteFileAsync(NewFile, "new\n", cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);

        _ = await workingCopy.Discard([TrackedFile, NewFile]).LastAsync(cancellationToken);
        var status = await workingCopy.GetStatus().CollectList().LastAsync(cancellationToken);

        await Assert.That(status).IsEmpty();
        await Assert.That(await File.ReadAllTextAsync(Path.Combine(repository.Path, TrackedFile), cancellationToken)).IsEqualTo(FirstContent);
        await Assert.That(File.Exists(Path.Combine(repository.Path, NewFile))).IsFalse();
    }

    /// <summary>Verifies that the diff of an untracked file shows every line as added.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetDiff_UntrackedFile_ShowsAddedLines(CancellationToken cancellationToken)
    {
        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        await repository.WriteFileAsync(NewFile, "alpha\nbeta\n", cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);

        var diff = await workingCopy.GetDiff(NewFile, staged: false).CollectList().LastAsync(cancellationToken);

        await Assert.That(diff).Contains("+alpha");
        await Assert.That(diff).Contains("+beta");
    }

    /// <summary>Verifies that applying one hunk to the staging area stages only that hunk.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplyPatch_OneHunkToStagingArea_StagesOnlyThatHunk(CancellationToken cancellationToken)
    {
        var lines = new string[HunkFileLines];
        for (var i = 0; i < lines.Length; i++)
        {
            lines[i] = $"line {i + 1}";
        }

        await using var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(TrackedFile, $"{string.Join('\n', lines)}\n", FirstSubject, cancellationToken);
        lines[0] = "changed first";
        lines[^1] = "changed last";
        await repository.WriteFileAsync(TrackedFile, $"{string.Join('\n', lines)}\n", cancellationToken);
        var workingCopy = new WorkingCopyManager(repository.Process);
        var diff = await workingCopy.GetDiff(TrackedFile, staged: false).CollectList().LastAsync(cancellationToken);

        _ = await workingCopy.ApplyPatch(FirstHunkPatch(diff), PatchTarget.StagingArea, reverse: false).LastAsync(cancellationToken);
        var staged = await workingCopy.GetDiff(TrackedFile, staged: true).CollectList().LastAsync(cancellationToken);

        await Assert.That(staged).Contains("+changed first");
        await Assert.That(staged).DoesNotContain("+changed last");
    }

    /// <summary>Builds a patch from the file header and the first hunk of a diff.</summary>
    /// <param name="diff">The diff lines.</param>
    /// <returns>The patch text.</returns>
    private static string FirstHunkPatch(IList<string> diff)
    {
        var hunks = 0;
        List<string> patch = [];
        foreach (var line in diff)
        {
            if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                hunks++;
                if (hunks > 1)
                {
                    break;
                }
            }

            patch.Add(line);
        }

        return string.Join('\n', patch);
    }

    /// <summary>Creates a repository with one commit and an unstaged change to <see cref="TrackedFile"/>.</summary>
    /// <param name="cancellationToken">Cancels the setup.</param>
    /// <returns>The repository.</returns>
    private static async Task<TemporaryGitRepository> CreateWithChangeAsync(CancellationToken cancellationToken)
    {
        var repository = await TemporaryGitRepository.CreateAsync(cancellationToken);
        _ = await repository.CommitFileAsync(TrackedFile, FirstContent, FirstSubject, cancellationToken);
        await repository.WriteFileAsync(TrackedFile, ChangedContent, cancellationToken);
        return repository;
    }
}

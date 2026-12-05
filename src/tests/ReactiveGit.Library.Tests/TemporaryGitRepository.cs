// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Runtime.CompilerServices;
using ReactiveGit.Library.GitProcess.Managers;

namespace ReactiveGit.Library.Tests;

/// <summary>A git repository in a new temporary directory, deleted when disposed.</summary>
internal sealed class TemporaryGitRepository : IAsyncDisposable
{
    /// <summary>The git command that sets repository configuration.</summary>
    private const string ConfigCommand = "config";

    /// <summary>Initializes a new instance of the <see cref="TemporaryGitRepository"/> class.</summary>
    /// <param name="path">The working tree directory.</param>
    private TemporaryGitRepository(string path)
    {
        Path = path;
        Process = new(path);
    }

    /// <summary>Gets the working tree directory.</summary>
    internal string Path { get; }

    /// <summary>Gets the process manager for the repository.</summary>
    internal GitProcessManager Process { get; }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Process.Dispose();
        DeleteDirectory(Path);
        return ValueTask.CompletedTask;
    }

    /// <summary>Creates an empty directory under the temporary folder.</summary>
    /// <returns>The directory path.</returns>
    internal static string CreateEmptyDirectory()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "reactivegit-tests", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>Creates a repository on a <c>main</c> branch with a test identity and signing turned off.</summary>
    /// <param name="cancellationToken">Cancels the setup.</param>
    /// <returns>The repository.</returns>
    internal static async Task<TemporaryGitRepository> CreateAsync(CancellationToken cancellationToken)
    {
        var repository = new TemporaryGitRepository(CreateEmptyDirectory());
        await repository.GitAsync(["init", "--initial-branch=main"], cancellationToken);
        await repository.GitAsync([ConfigCommand, "user.name", "Test User"], cancellationToken);
        await repository.GitAsync([ConfigCommand, "user.email", "test@example.com"], cancellationToken);
        await repository.GitAsync([ConfigCommand, "commit.gpgsign", "false"], cancellationToken);
        await repository.GitAsync([ConfigCommand, "tag.gpgsign", "false"], cancellationToken);
        return repository;
    }

    /// <summary>Deletes a directory tree, clearing read-only flags that git sets on object files.</summary>
    /// <param name="path">The directory.</param>
    internal static void DeleteDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(path, recursive: true);
    }

    /// <summary>Runs git in the repository.</summary>
    /// <param name="arguments">The git arguments.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>The standard output lines.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<IList<string>> GitAsync(string[] arguments, CancellationToken cancellationToken) =>
        Process.RunGit(arguments).ToList().ToTask(cancellationToken);

    /// <summary>Writes a file, stages it and commits it.</summary>
    /// <param name="fileName">The file name relative to the working tree.</param>
    /// <param name="content">The file content.</param>
    /// <param name="message">The commit message.</param>
    /// <param name="cancellationToken">Cancels the commands.</param>
    /// <returns>The new commit SHA.</returns>
    internal async Task<string> CommitFileAsync(string fileName, string content, string message, CancellationToken cancellationToken)
    {
        await WriteFileAsync(fileName, content, cancellationToken);
        await GitAsync(["add", "--", fileName], cancellationToken);
        await GitAsync(["commit", "--message", message], cancellationToken);
        var head = await GitAsync(["rev-parse", "HEAD"], cancellationToken);
        return head[0];
    }

    /// <summary>Writes a file in the working tree without staging it.</summary>
    /// <param name="fileName">The file name relative to the working tree.</param>
    /// <param name="content">The file content.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task WriteFileAsync(string fileName, string content, CancellationToken cancellationToken) =>
        File.WriteAllTextAsync(System.IO.Path.Combine(Path, fileName), content, cancellationToken);
}

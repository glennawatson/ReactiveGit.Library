// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using ReactiveGit.Library.Core.Exceptions;
using ReactiveGit.Library.GitProcess.Compat;
using ReactiveGit.Library.GitProcess.Helpers;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>
/// Runs git as a child process against one repository. Commands for the same repository run one at a time so they
/// do not fight over git's index lock.
/// </summary>
[DebuggerDisplay("{RepositoryPath,nq}")]
public sealed class GitProcessManager : IGitProcessManager, IDisposable
{
    /// <summary>Arguments that turn off colour, paging and path quoting so the output is plain text.</summary>
    private static readonly string[] StandardArguments =
    [
        "--no-pager",
        "-c", "color.ui=false",
        "-c", "diff.mnemonicprefix=false",
        "-c", "core.quotepath=false",
    ];

    /// <summary>Lets one git command run at a time in this repository.</summary>
    private readonly SemaphoreSlim _repositoryLock = new(1, 1);

    /// <summary>Serialises calls into <see cref="_gitOutput"/>, which commands publish to from several threads.</summary>
    private readonly Lock _outputGate = new();

    /// <summary>Publishes the output of commands that asked to be shown.</summary>
    private readonly Signal<string> _gitOutput = new();

    /// <summary>Publishes after each command finishes.</summary>
    private readonly Signal<RxVoid> _gitUpdated = new();

    /// <summary>The git executable chosen by the caller, or <see langword="null"/> to search for one.</summary>
    private readonly string? _gitExecutablePath;

    /// <summary>Initializes a new instance of the <see cref="GitProcessManager"/> class that finds git with <see cref="GitExecutableLocator"/>.</summary>
    /// <param name="repoDirectory">The repository's working tree directory.</param>
    public GitProcessManager(string repoDirectory)
        : this(repoDirectory, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GitProcessManager"/> class.</summary>
    /// <param name="repoDirectory">The repository's working tree directory.</param>
    /// <param name="gitExecutablePath">The git executable to run, or <see langword="null"/> to find it with <see cref="GitExecutableLocator"/>.</param>
    public GitProcessManager(string repoDirectory, string? gitExecutablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repoDirectory);
        RepositoryPath = repoDirectory;
        _gitExecutablePath = gitExecutablePath;
    }

    /// <inheritdoc/>
    public IObservable<string> GitOutput => _gitOutput;

    /// <inheritdoc/>
    public IObservable<RxVoid> GitUpdated => _gitUpdated;

    /// <inheritdoc/>
    public string RepositoryPath { get; }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string> RunGit(IEnumerable<string> gitArguments) => RunGit(gitArguments, GitRunOptions.Default);

    /// <inheritdoc/>
    public IObservable<string> RunGit(IEnumerable<string> gitArguments, GitRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(gitArguments);
        ArgumentNullException.ThrowIfNull(options);

        // Copy now so later changes to the caller's collection cannot change what a later subscription runs.
        string[] arguments = options.IncludeStandardArguments ? [.. StandardArguments, .. gitArguments] : [.. gitArguments];

        // Disposing the subscription cancels the token, which kills git and stops the readers.
        return Signal.Create<string>(async (observer, token) =>
        {
            await RunGitAsync(arguments, options, observer, token).ConfigureAwait(false);
            return Scope.Empty;
        });
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _gitOutput.Dispose();
        _gitUpdated.Dispose();
        _repositoryLock.Dispose();
    }

    /// <summary>Reads lines from a stream until it ends.</summary>
    /// <param name="reader">The stream reader.</param>
    /// <param name="onLine">Called with each line.</param>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <returns>A task that completes at the end of the stream.</returns>
    private static async Task ReadLinesAsync(StreamReader reader, Action<string> onLine, CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            onLine(line);
        }
    }

    /// <summary>Kills a running process and its children.</summary>
    /// <param name="process">The process.</param>
    private static void KillProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The process exited between the check and the kill.
        }
    }

    /// <summary>Runs one git command and reports its output and result to the observer.</summary>
    /// <param name="arguments">The full argument list.</param>
    /// <param name="options">The options for this command.</param>
    /// <param name="observer">Receives each standard output line, then completion or the failure.</param>
    /// <param name="cancellationToken">Kills git and stops reading when the subscription is disposed.</param>
    /// <returns>A task that completes when git has exited.</returns>
    private async Task RunGitAsync(string[] arguments, GitRunOptions options, IObserver<string> observer, CancellationToken cancellationToken)
    {
        var gitPath = _gitExecutablePath ?? GitExecutableLocator.FindGitExecutable();
        if (gitPath is null)
        {
            observer.OnError(new GitProcessException("Cannot find the git executable. Install git or add it to PATH."));
            return;
        }

        var commandText = string.Join(' ', arguments);
        if (options.ShowInOutput)
        {
            PublishOutput($"execute: git {commandText}");
        }

        GitProcessException? failure;
        await _repositoryLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            failure = await RunProcessAsync(gitPath, arguments, commandText, options, observer, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _ = _repositoryLock.Release();
        }

        // Watchers hear about the change before the caller sees the command finish, so a caller that refreshes on
        // completion never reads state older than the watchers do. Reads are left out, or a view that reloads on
        // GitUpdated would reload again after every read it makes.
        if (options.ChangesRepository)
        {
            _gitUpdated.OnNext(RxVoid.Default);
        }

        if (failure is null)
        {
            observer.OnCompleted();
        }
        else
        {
            observer.OnError(failure);
        }
    }

    /// <summary>Starts git, streams its output and reports how it exited.</summary>
    /// <param name="gitPath">The git executable.</param>
    /// <param name="arguments">The full argument list.</param>
    /// <param name="commandText">The arguments as one string for messages.</param>
    /// <param name="options">The options for this command.</param>
    /// <param name="observer">Receives each standard output line.</param>
    /// <param name="cancellationToken">Kills git and stops reading.</param>
    /// <returns>The failure, or <see langword="null"/> when git exited with code zero.</returns>
    private async Task<GitProcessException?> RunProcessAsync(
        string gitPath,
        string[] arguments,
        string commandText,
        GitRunOptions options,
        IObserver<string> observer,
        CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = CreateStartInfo(gitPath, arguments, options.EnvironmentVariables, options.StandardInput is not null) };
        if (!process.Start())
        {
            return new($"Could not start git {commandText}.");
        }

        await using var killOnCancel = cancellationToken.UnsafeRegister(static state => KillProcess((Process)state!), process);

        var collector = new OutputCollector(observer, options.ShowInOutput ? PublishOutput : null);
        var stdout = ReadLinesAsync(process.StandardOutput, collector.OnStandardOutput, cancellationToken);
        var stderr = ReadLinesAsync(process.StandardError, collector.OnStandardError, cancellationToken);

        // Input is written after the readers start, so git cannot block on a full output pipe while we write.
        if (options.StandardInput is { } input)
        {
            await process.StandardInput.WriteAsync(input.AsMemory(), cancellationToken).ConfigureAwait(false);
            process.StandardInput.Close();
        }

        await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
        var (exitCode, signal) = await ProcessExitWaiter.WaitAsync(process, cancellationToken).ConfigureAwait(false);

        if (signal is not null)
        {
            return new($"git {commandText} was terminated by signal {signal}.");
        }

        return exitCode != 0 ? new(commandText, collector.AllOutput, exitCode) : null;
    }

    /// <summary>Builds the start information for a git process.</summary>
    /// <param name="gitPath">The git executable.</param>
    /// <param name="arguments">The full argument list.</param>
    /// <param name="environment">Extra environment variables, or <see langword="null"/> for none.</param>
    /// <param name="redirectInput">Whether standard input is written to.</param>
    /// <returns>The start information.</returns>
    private ProcessStartInfo CreateStartInfo(string gitPath, string[] arguments, IReadOnlyDictionary<string, string>? environment, bool redirectInput)
    {
        var startInfo = new ProcessStartInfo(gitPath)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = redirectInput,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = RepositoryPath,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        if (redirectInput)
        {
            startInfo.StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        }

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        // Git must never stop and wait for a password or editor nobody can see.
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        if (environment is not null)
        {
            foreach (var (key, value) in environment)
            {
                startInfo.Environment[key] = value;
            }
        }

        return startInfo;
    }

    /// <summary>Publishes a line to <see cref="GitOutput"/>.</summary>
    /// <param name="line">The line.</param>
    private void PublishOutput(string line)
    {
        lock (_outputGate)
        {
            _gitOutput.OnNext(line);
        }
    }

    /// <summary>
    /// Collects the output of one git run. The stdout and stderr readers run at the same time, so the observer and the
    /// shared buffer are only touched under one lock.
    /// </summary>
    /// <param name="observer">Receives each standard output line.</param>
    /// <param name="shown">Copies every line to the shown output, or <see langword="null"/> when the command is not shown.</param>
    private sealed class OutputCollector(IObserver<string> observer, Action<string>? shown)
    {
        /// <summary>Serialises observer calls and buffer writes from the two readers.</summary>
        private readonly Lock _gate = new();

        /// <summary>Every stdout and stderr line, used for the failure message.</summary>
        private readonly StringBuilder _allOutput = new();

        /// <summary>Gets every line read so far.</summary>
        public string AllOutput
        {
            get
            {
                lock (_gate)
                {
                    return _allOutput.ToString();
                }
            }
        }

        /// <summary>Records a standard output line and passes it to the observer.</summary>
        /// <param name="line">The line.</param>
        public void OnStandardOutput(string line)
        {
            lock (_gate)
            {
                _ = _allOutput.AppendLine(line);
                observer.OnNext(line);
            }

            shown?.Invoke(line);
        }

        /// <summary>Records a standard error line.</summary>
        /// <param name="line">The line.</param>
        public void OnStandardError(string line)
        {
            lock (_gate)
            {
                _ = _allOutput.AppendLine(line);
            }

            shown?.Invoke(line);
        }
    }
}

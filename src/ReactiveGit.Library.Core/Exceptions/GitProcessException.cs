// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.Exceptions;

/// <summary>The exception raised when a git operation does not complete as expected.</summary>
[System.Diagnostics.DebuggerDisplay("GitProcessException: {CommandName}")]
public sealed class GitProcessException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="GitProcessException"/> class.</summary>
    public GitProcessException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GitProcessException"/> class.</summary>
    /// <param name="message">The message describing the failure.</param>
    public GitProcessException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GitProcessException"/> class.</summary>
    /// <param name="message">The message describing the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public GitProcessException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GitProcessException"/> class for a git command that exited with an error.</summary>
    /// <param name="commandName">The git arguments that were run.</param>
    /// <param name="processOutput">The output git wrote before it failed.</param>
    /// <param name="exitCode">The exit code git returned.</param>
    public GitProcessException(string commandName, string processOutput, int exitCode)
        : base($"git {commandName} failed with exit code {exitCode}.{Environment.NewLine}{processOutput}")
    {
        CommandName = commandName;
        ProcessOutput = processOutput;
        ExitCode = exitCode;
    }

    /// <summary>Gets the git arguments that were run.</summary>
    public string? CommandName { get; }

    /// <summary>Gets the output git wrote before it failed.</summary>
    public string? ProcessOutput { get; }

    /// <summary>Gets the exit code git returned, or <see langword="null"/> when the failure did not come from git's exit code.</summary>
    public int? ExitCode { get; }
}

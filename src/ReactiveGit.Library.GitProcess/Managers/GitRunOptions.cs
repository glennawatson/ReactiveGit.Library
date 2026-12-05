// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Managers;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Options for one git command run by <see cref="IGitProcessManager"/>.</summary>
[System.Diagnostics.DebuggerDisplay("GitRunOptions: {EnvironmentVariables}")]
public sealed record GitRunOptions
{
    /// <summary>Gets the default options: standard arguments on, output not shown, no extra environment and no input.</summary>
    public static GitRunOptions Default { get; } = new();

    /// <summary>Gets options that copy the command and its output to <see cref="IGitRepositoryManager.GitOutput"/>.</summary>
    public static GitRunOptions Shown { get; } = new() { ShowInOutput = true };

    /// <summary>Gets the environment variables to set for the git process.</summary>
    public IReadOnlyDictionary<string, string>? EnvironmentVariables { get; init; }

    /// <summary>Gets a value indicating whether to add arguments that turn off colour, paging and path quoting.</summary>
    public bool IncludeStandardArguments { get; init; } = true;

    /// <summary>Gets a value indicating whether to copy the command and its output to <see cref="IGitRepositoryManager.GitOutput"/>.</summary>
    public bool ShowInOutput { get; init; }

    /// <summary>Gets the text written to git's standard input, or <see langword="null"/> for none.</summary>
    public string? StandardInput { get; init; }
}

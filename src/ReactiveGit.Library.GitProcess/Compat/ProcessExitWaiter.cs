// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace ReactiveGit.Library.GitProcess.Compat;

/// <summary>Waits for a process to exit and reports how it ended on every target framework.</summary>
internal static class ProcessExitWaiter
{
    /// <summary>Waits for the process to exit.</summary>
    /// <param name="process">The started process.</param>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>The exit code, and the signal name when the process was killed by a signal.</returns>
    internal static async Task<(int ExitCode, string? Signal)> WaitAsync(Process process, CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        // .NET 11 reports a signal separately, so a killed process is not mistaken for one that chose its exit code.
        var status = await process.WaitForExitStatusAsync(cancellationToken).ConfigureAwait(false);
        return (status.ExitCode, status.Signal?.ToString());
#else
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return (process.ExitCode, null);
#endif
    }
}

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.GitProcess.Helpers;

namespace ReactiveGit.Library.Tests.GitProcess;

/// <summary>Tests for <see cref="GitExecutableLocator"/>.</summary>
public class GitExecutableLocatorTests
{
    /// <summary>The first directory on the fake PATH.</summary>
    private static readonly string FirstDirectory = Path.Combine(Path.GetTempPath(), "first");

    /// <summary>The second directory on the fake PATH.</summary>
    private static readonly string SecondDirectory = Path.Combine(Path.GetTempPath(), "second");

    /// <summary>Verifies that the first PATH entry holding git wins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindGitExecutable_GitOnPath_ReturnsFirstMatch()
    {
        var path = string.Join(Path.PathSeparator, FirstDirectory, SecondDirectory);
        HashSet<string> existing = [Path.Combine(SecondDirectory, "git")];

        var found = GitExecutableLocator.FindGitExecutable(path, isWindows: false, existing.Contains);

        await Assert.That(found).IsEqualTo(Path.Combine(SecondDirectory, "git"));
    }

    /// <summary>Verifies that Windows looks for <c>git.exe</c> and strips quotes from PATH entries.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindGitExecutable_WindowsQuotedPathEntry_ReturnsGitExe()
    {
        var path = $"\"{FirstDirectory}\"";
        HashSet<string> existing = [Path.Combine(FirstDirectory, "git.exe")];

        var found = GitExecutableLocator.FindGitExecutable(path, isWindows: true, existing.Contains);

        await Assert.That(found).IsEqualTo(Path.Combine(FirstDirectory, "git.exe"));
    }

    /// <summary>Verifies that a Unix system without git on PATH reports nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindGitExecutable_NotOnPathOnUnix_ReturnsNull()
    {
        var found = GitExecutableLocator.FindGitExecutable(FirstDirectory, isWindows: false, static _ => false);

        await Assert.That(found).IsNull();
    }

    /// <summary>Verifies that an empty PATH is handled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindGitExecutable_EmptyPath_ReturnsNull()
    {
        var found = GitExecutableLocator.FindGitExecutable(null, isWindows: false, static _ => true);

        await Assert.That(found).IsNull();
    }

    /// <summary>Verifies that the machine running the tests has git, which the other tests need.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindGitExecutable_ThisMachine_FindsGit() =>
        await Assert.That(GitExecutableLocator.FindGitExecutable()).IsNotNull();
}

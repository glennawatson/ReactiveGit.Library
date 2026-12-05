// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.Managers;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Helpers;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.GitProcess.Managers;

/// <summary>Reads commit changes, file history and blame by running git.</summary>
[System.Diagnostics.DebuggerDisplay("HistoryManager: {_gitProcessManager}")]
public sealed class HistoryManager : IHistoryManager
{
    /// <summary>Compares a merge commit with its first parent, which shows what the merge brought in.</summary>
    private const string FirstParentDiff = "--diff-merges=first-parent";

    /// <summary>Ends the options so a path that starts with a dash is not read as an option.</summary>
    private const string EndOfOptions = "--";

    /// <summary>The process manager that runs git.</summary>
    private readonly IGitProcessManager _gitProcessManager;

    /// <summary>The branch manager that commits use to read their full message.</summary>
    private readonly IBranchManager _branchManager;

    /// <summary>Initializes a new instance of the <see cref="HistoryManager"/> class.</summary>
    /// <param name="gitProcessManager">The process manager that runs git.</param>
    /// <param name="branchManager">The branch manager that commits use to read their full message.</param>
    public HistoryManager(IGitProcessManager gitProcessManager, IBranchManager branchManager)
    {
        ArgumentNullException.ThrowIfNull(gitProcessManager);
        ArgumentNullException.ThrowIfNull(branchManager);
        _gitProcessManager = gitProcessManager;
        _branchManager = branchManager;
    }

    /// <inheritdoc/>
    public IObservable<GitChangedFile> GetChangedFiles(IGitIdObject commit)
    {
        ArgumentNullException.ThrowIfNull(commit);

        // --format= drops the commit header so only the name-status lines remain. --root lists the files of a first commit.
        return _gitProcessManager.RunGit(["show", "--format=", "--name-status", "--find-renames", "--root", FirstParentDiff, commit.Sha])
            .Map(ParseNameStatus)
            .Keep(static file => file is not null)
            .Map(static file => file!);
    }

    /// <inheritdoc/>
    public IObservable<string> GetCommitDiff(IGitIdObject commit, string? path)
    {
        ArgumentNullException.ThrowIfNull(commit);

        List<string> arguments = ["show", "--format=", "--patch", "--find-renames", "--root", FirstParentDiff, commit.Sha];
        if (path is not null)
        {
            arguments.AddRange([EndOfOptions, path]);
        }

        return _gitProcessManager.RunGit(arguments);
    }

    /// <inheritdoc/>
    public IObservable<GitCommit> GetFileHistory(string path, int limit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentOutOfRangeException.ThrowIfNegative(limit);

        List<string> arguments = ["log", GitLogFormat.Argument, "--follow"];
        if (limit > 0)
        {
            arguments.Add($"--max-count={limit}");
        }

        arguments.AddRange([EndOfOptions, path]);
        return _gitProcessManager.RunGit(arguments)
            .Map(line => GitLogFormat.Parse(line, _branchManager))
            .Keep(static commit => commit is not null)
            .Map(static commit => commit!);
    }

    /// <inheritdoc/>
    public IObservable<GitBlameLine> Blame(string path, IGitIdObject? revision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        List<string> arguments = ["blame", "--line-porcelain"];
        if (revision is not null)
        {
            arguments.Add(revision.Sha);
        }

        arguments.AddRange([EndOfOptions, path]);

        // Line porcelain repeats the commit details before every line, so each line can be read on its own.
        return Signal.Create<GitBlameLine>(observer =>
        {
            var reader = new BlamePorcelainReader(observer);
            return _gitProcessManager.RunGit(arguments).Subscribe(reader);
        });
    }

    /// <summary>Parses one <c>--name-status</c> line: the state letters, a tab, the path, and for a rename or copy a tab and the new path.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The changed file, or <see langword="null"/> for a blank line.</returns>
    private static GitChangedFile? ParseNameStatus(string line)
    {
        var fields = line.Split('\t');
        if (fields.Length < 2 || fields[0].Length == 0)
        {
            return null;
        }

        var state = PorcelainStatusParser.ToState(fields[0][0]);
        return fields.Length >= 3
            ? new(GitPathText.Unquote(fields[2]), GitPathText.Unquote(fields[1]), state)
            : new(GitPathText.Unquote(fields[1]), null, state);
    }

    /// <summary>Turns the lines of <c>git blame --line-porcelain</c> into blame lines.</summary>
    /// <param name="observer">Receives each blame line.</param>
    private sealed class BlamePorcelainReader(IObserver<GitBlameLine> observer) : IObserver<string>
    {
        /// <summary>The length of a full SHA-1 commit id, which starts each entry header.</summary>
        private const int MinimumShaLength = 40;

        /// <summary>The length of the abbreviated SHA shown for each line.</summary>
        private const int ShortShaLength = 7;

        /// <summary>The length of a git time zone such as <c>+1000</c>.</summary>
        private const int ZoneLength = 5;

        /// <summary>The number of digits for the hours, and for the minutes, of a git time zone.</summary>
        private const int ZoneFieldLength = 2;

        /// <summary>The SHA of the entry being read.</summary>
        private string _sha = string.Empty;

        /// <summary>The final line number of the entry being read.</summary>
        private int _lineNumber;

        /// <summary>The author of the entry being read.</summary>
        private string _author = string.Empty;

        /// <summary>The author time of the entry being read, in seconds since the Unix epoch.</summary>
        private long _authorTime;

        /// <summary>The author time zone of the entry being read, such as <c>+1000</c>.</summary>
        private string _authorZone = "+0000";

        /// <summary>The commit subject of the entry being read.</summary>
        private string _summary = string.Empty;

        /// <inheritdoc/>
        public void OnNext(string value)
        {
            // A tab starts the line content, which ends the entry.
            if (value.StartsWith('\t'))
            {
                var time = DateTimeOffset.FromUnixTimeSeconds(_authorTime).ToOffset(ParseZone(_authorZone));
                observer.OnNext(new(_lineNumber, _sha, _sha[..Math.Min(ShortShaLength, _sha.Length)], _author, time, _summary, value[1..]));
                return;
            }

            var space = value.IndexOf(' ', StringComparison.Ordinal);
            var key = space < 0 ? value : value[..space];
            var rest = space < 0 ? string.Empty : value[(space + 1)..];
            if (key.Length >= MinimumShaLength && IsHex(key))
            {
                // The header is "<sha> <original line> <final line> [<lines in group>]".
                _sha = key;
                var numbers = rest.Split(' ');
                _lineNumber = numbers.Length > 1 ? int.Parse(numbers[1], CultureInfo.InvariantCulture) : 0;
                return;
            }

            switch (key)
            {
                case "author":
                {
                    _author = rest;
                    break;
                }

                case "author-time":
                {
                    _authorTime = long.Parse(rest, CultureInfo.InvariantCulture);
                    break;
                }

                case "author-tz":
                {
                    _authorZone = rest;
                    break;
                }

                case "summary":
                {
                    _summary = rest;
                    break;
                }
            }
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => observer.OnError(error);

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => observer.OnCompleted();

        /// <summary>Checks that a word is all hexadecimal digits.</summary>
        /// <param name="word">The word.</param>
        /// <returns><see langword="true"/> when every character is a hexadecimal digit.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsHex(string word)
        {
            foreach (var character in word)
            {
                if (!char.IsAsciiHexDigit(character))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Parses a git time zone such as <c>+1000</c> or <c>-0530</c>.</summary>
        /// <param name="zone">The zone.</param>
        /// <returns>The offset from UTC.</returns>
        private static TimeSpan ParseZone(string zone)
        {
            if (zone.Length != ZoneLength || zone[0] is not ('+' or '-'))
            {
                return TimeSpan.Zero;
            }

            var hours = int.Parse(zone.AsSpan(1, ZoneFieldLength), CultureInfo.InvariantCulture);
            var minutes = int.Parse(zone.AsSpan(1 + ZoneFieldLength, ZoneFieldLength), CultureInfo.InvariantCulture);
            var offset = new TimeSpan(hours, minutes, 0);
            return zone[0] == '-' ? -offset : offset;
        }
    }
}

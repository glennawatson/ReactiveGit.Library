// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveGit.Library.Core.ExtensionMethods;

/// <summary>String helpers for git output.</summary>
public static class StringExtensions
{
    /// <summary>Extension members for <c>string</c>.</summary>
    /// <param name="input">The text.</param>
    extension(string input)
    {
        /// <summary>Removes leading and trailing new lines and white space.</summary>
        /// <returns>The trimmed text.</returns>
        public string TrimEmptyLines()
        {
            ArgumentNullException.ThrowIfNull(input);
            return input.Trim();
        }
    }

    /// <summary>Extension members for <c>string?</c>.</summary>
    /// <param name="str">The text, which may be <see langword="null"/>.</param>
    extension(string? str)
    {
        /// <summary>Splits text into its non-empty lines.</summary>
        /// <returns>The non-empty lines, or an empty array when the text is <see langword="null"/>.</returns>
        public string[] ToArrayOfLines() =>
            str is null ? [] : str.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
    }
}

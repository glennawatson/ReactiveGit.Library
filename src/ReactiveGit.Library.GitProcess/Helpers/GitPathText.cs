// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace ReactiveGit.Library.GitProcess.Helpers;

/// <summary>Reads paths the way git prints them.</summary>
internal static class GitPathText
{
    /// <summary>The number of digits in an octal byte escape.</summary>
    private const int OctalDigits = 3;

    /// <summary>The base of an octal escape.</summary>
    private const int OctalBase = 8;

    /// <summary>The most bytes one UTF-16 character or surrogate pair needs in UTF-8.</summary>
    private const int MaxUtf8BytesPerCharacter = 4;

    /// <summary>The number of quote characters that wrap a quoted path.</summary>
    private const int QuoteCount = 2;

    /// <summary>
    /// Removes git's quoting from a path. Git wraps a path in double quotes and escapes it like a C string when it holds
    /// a quote, a backslash or a control character. With <c>core.quotepath=false</c> other characters are printed as is.
    /// </summary>
    /// <param name="path">The path as git printed it.</param>
    /// <returns>The path.</returns>
    internal static string Unquote(string path)
    {
        if (path.Length < QuoteCount || path[0] != '"' || path[^1] != '"')
        {
            return path;
        }

        // Octal escapes are UTF-8 bytes, so the text is rebuilt as bytes and decoded once.
        var body = path.AsSpan(1, path.Length - QuoteCount);
        var bytes = new List<byte>(body.Length);
        var index = 0;
        while (index < body.Length)
        {
            index = body[index] == '\\' && index + 1 < body.Length
                ? ReadEscape(body, index + 1, bytes)
                : ReadCharacter(body, index, bytes);
        }

        return Encoding.UTF8.GetString([.. bytes]);
    }

    /// <summary>Adds the UTF-8 bytes of one character, or of a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <param name="bytes">Receives the bytes.</param>
    /// <returns>The index after the character.</returns>
    private static int ReadCharacter(ReadOnlySpan<char> text, int index, List<byte> bytes)
    {
        var length = char.IsHighSurrogate(text[index]) && index + 1 < text.Length ? QuoteCount : 1;
        Span<byte> utf8 = stackalloc byte[MaxUtf8BytesPerCharacter];
        var written = Encoding.UTF8.GetBytes(text.Slice(index, length), utf8);
        bytes.AddRange(utf8[..written]);
        return index + length;
    }

    /// <summary>Adds the byte that one escape sequence stands for.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character after the backslash.</param>
    /// <param name="bytes">Receives the byte.</param>
    /// <returns>The index after the escape sequence.</returns>
    private static int ReadEscape(ReadOnlySpan<char> text, int index, List<byte> bytes)
    {
        var escaped = text[index];
        if (escaped is >= '0' and <= '7' && index + OctalDigits <= text.Length)
        {
            bytes.Add((byte)ReadOctal(text.Slice(index, OctalDigits)));
            return index + OctalDigits;
        }

        bytes.Add((byte)ToControlCharacter(escaped));
        return index + 1;
    }

    /// <summary>Maps the letter of a C escape to the character it stands for.</summary>
    /// <param name="letter">The letter after the backslash.</param>
    /// <returns>The character.</returns>
    private static char ToControlCharacter(char letter) => letter switch
    {
        'a' => '\a',
        'b' => '\b',
        'f' => '\f',
        'n' => '\n',
        'r' => '\r',
        't' => '\t',
        'v' => '\v',
        _ => letter,
    };

    /// <summary>Reads three octal digits.</summary>
    /// <param name="digits">The digits.</param>
    /// <returns>The value.</returns>
    private static int ReadOctal(ReadOnlySpan<char> digits)
    {
        var value = 0;
        foreach (var digit in digits)
        {
            value = (value * OctalBase) + (digit - '0');
        }

        return value;
    }
}

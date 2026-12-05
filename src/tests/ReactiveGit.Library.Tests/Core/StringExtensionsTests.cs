// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.ExtensionMethods;

namespace ReactiveGit.Library.Tests.Core;

/// <summary>Tests for <see cref="StringExtensions"/>.</summary>
public class StringExtensionsTests
{
    /// <summary>Verifies that null text gives no lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToArrayOfLines_Null_ReturnsEmpty() =>
        await Assert.That(((string?)null).ToArrayOfLines()).IsEmpty();

    /// <summary>Verifies that Windows and Unix line endings split the same way and blank lines are dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToArrayOfLines_MixedLineEndings_ReturnsNonEmptyLines() =>
        await Assert.That("one\r\ntwo\n\nthree\n".ToArrayOfLines()).IsEquivalentTo(["one", "two", "three"]);

    /// <summary>Verifies that leading and trailing new lines and spaces are removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TrimEmptyLines_SurroundingWhiteSpace_IsRemoved() =>
        await Assert.That("\n\n  message body \r\n\n".TrimEmptyLines()).IsEqualTo("message body");
}

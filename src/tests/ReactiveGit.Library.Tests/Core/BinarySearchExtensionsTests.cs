// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveGit.Library.Core.ExtensionMethods;

namespace ReactiveGit.Library.Tests.Core;

/// <summary>Tests for <see cref="BinarySearchExtensions"/>.</summary>
public class BinarySearchExtensionsTests
{
    /// <summary>The index of the middle item in the test lists.</summary>
    private const int MiddleIndex = 2;

    /// <summary>The key searched for by key.</summary>
    private const int SearchedId = 8;

    /// <summary>The sorted list searched by each test.</summary>
    private static readonly int[] Sorted = [1, 3, 5, 7, 9];

    /// <summary>Verifies that a value in the list returns its index.</summary>
    /// <param name="value">The value to find.</param>
    /// <param name="expected">The index of the value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1, 0)]
    [Arguments(5, 2)]
    [Arguments(9, 4)]
    public async Task BinarySearchIndexOf_ValuePresent_ReturnsIndex(int value, int expected) =>
        await Assert.That(Sorted.BinarySearchIndexOf(value)).IsEqualTo(expected);

    /// <summary>Verifies that a missing value returns the complement of its insertion point.</summary>
    /// <param name="value">The value to find.</param>
    /// <param name="insertAt">The index where the value would be inserted.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(4, 2)]
    [Arguments(10, 5)]
    public async Task BinarySearchIndexOf_ValueMissing_ReturnsComplementOfInsertionPoint(int value, int insertAt) =>
        await Assert.That(~Sorted.BinarySearchIndexOf(value)).IsEqualTo(insertAt);

    /// <summary>Verifies that a custom comparer controls the order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BinarySearchIndexOf_WithComparer_UsesComparerOrder()
    {
        string[] names = ["delta", "Charlie", "bravo", "Alpha"];
        var descending = Comparer<string>.Create(static (x, y) => string.Compare(y, x, StringComparison.OrdinalIgnoreCase));

        await Assert.That(names.BinarySearchIndexOf("BRAVO", descending)).IsEqualTo(MiddleIndex);
    }

    /// <summary>Verifies that searching by a key finds the item with that key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BinarySearchIndexOfBy_KeySelector_FindsItem()
    {
        string[] items = ["2:two", "4:four", "8:eight"];

        var index = items.BinarySearchIndexOfBy(static (item, id) => ParseId(item).CompareTo(id), SearchedId);

        await Assert.That(index).IsEqualTo(MiddleIndex);
    }

    /// <summary>Verifies that an empty list returns the complement of zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BinarySearchIndexOf_EmptyList_ReturnsComplementOfZero() =>
        await Assert.That(Array.Empty<int>().BinarySearchIndexOf(SearchedId)).IsEqualTo(~0);

    /// <summary>Reads the number before the colon in an item.</summary>
    /// <param name="item">The item, such as <c>2:two</c>.</param>
    /// <returns>The number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ParseId(string item) =>
        int.Parse(item.AsSpan(0, item.IndexOf(':', StringComparison.Ordinal)), System.Globalization.CultureInfo.InvariantCulture);
}

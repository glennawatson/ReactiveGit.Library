// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace ReactiveGit.Library.Core.ExtensionMethods;

/// <summary>Binary search over sorted lists.</summary>
public static class BinarySearchExtensions
{
    /// <summary>Extension members for <c>IReadOnlyList&lt;TItem&gt;</c>.</summary>
    /// <typeparam name="TItem">The list item type.</typeparam>
    /// <param name="list">The sorted list to search.</param>
    extension<TItem>(IReadOnlyList<TItem> list)
    {
        /// <summary>Searches a sorted list for a value.</summary>
        /// <param name="targetValue">The value to find.</param>
        /// <returns>The index of the value, or the bitwise complement of the index where it would be inserted.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int BinarySearchIndexOf(TItem targetValue) => list.BinarySearchIndexOf(targetValue, Comparer<TItem>.Default);

        /// <summary>Searches a sorted list for a value with a comparer.</summary>
        /// <param name="targetValue">The value to find.</param>
        /// <param name="comparer">The comparer.</param>
        /// <returns>The index of the value, or the bitwise complement of the index where it would be inserted.</returns>
        public int BinarySearchIndexOf(TItem targetValue, IComparer<TItem> comparer)
        {
            ArgumentNullException.ThrowIfNull(comparer);
            return list.BinarySearchIndexOfBy(comparer.Compare, targetValue);
        }

        /// <summary>Searches a sorted list for a value, comparing each item to the value with a custom function.</summary>
        /// <typeparam name="TValue">The type of value searched for.</typeparam>
        /// <param name="comparer">Returns a negative number when the item sorts before the value, 0 when equal, and a positive number after.</param>
        /// <param name="value">The value to find.</param>
        /// <returns>The index of the value, or the bitwise complement of the index where it would be inserted.</returns>
        public int BinarySearchIndexOfBy<TValue>(Func<TItem, TValue, int> comparer, TValue value)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(comparer);

            var lo = 0;
            var hi = list.Count - 1;
            while (lo <= hi)
            {
                var i = lo + ((hi - lo) >> 1);
                var order = comparer(list[i], value);

                if (order == 0)
                {
                    return i;
                }

                if (order < 0)
                {
                    lo = i + 1;
                }
                else
                {
                    hi = i - 1;
                }
            }

            return ~lo;
        }
    }
}

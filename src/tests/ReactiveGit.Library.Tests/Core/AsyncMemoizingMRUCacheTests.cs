// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;

namespace ReactiveGit.Library.Tests.Core;

/// <summary>Tests for <see cref="AsyncMemoizingMRUCache{TParam, TVal}"/>.</summary>
public class AsyncMemoizingMRUCacheTests
{
    /// <summary>A size limit large enough that nothing is evicted.</summary>
    private const int RoomyCacheSize = 4;

    /// <summary>A size limit small enough to force eviction.</summary>
    private const int TwoEntryCacheSize = 2;

    /// <summary>The number of calculations when a key is calculated a second time.</summary>
    private const int TwoCalculations = 2;

    /// <summary>The first key.</summary>
    private const int FirstKey = 1;

    /// <summary>The second key.</summary>
    private const int SecondKey = 2;

    /// <summary>The third key.</summary>
    private const int ThirdKey = 3;

    /// <summary>The value calculated for <see cref="FirstKey"/>.</summary>
    private const string FirstValue = "value 1";

    /// <summary>Verifies that a cached key does not run the calculation again.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAsync_SameKeyTwice_CalculatesOnce(CancellationToken cancellationToken)
    {
        var counter = new CountingCalculation();
        var cache = new AsyncMemoizingMRUCache<int, string>(counter.Function, RoomyCacheSize);

        var first = await cache.GetAsync(FirstKey, null, cancellationToken);
        var second = await cache.GetAsync(FirstKey, null, cancellationToken);

        await Assert.That(first).IsEqualTo(FirstValue);
        await Assert.That(second).IsEqualTo(FirstValue);
        await Assert.That(counter.Calls).IsEqualTo(1);
    }

    /// <summary>Verifies that callers asking while a calculation runs share it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAsync_WhileCalculating_SharesTask(CancellationToken cancellationToken)
    {
        var gate = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;
        var cache = new AsyncMemoizingMRUCache<int, string>(
            (_, _, _) =>
            {
                started++;
                return gate.Task;
            },
            RoomyCacheSize);

        var first = cache.GetAsync(FirstKey, null, cancellationToken);
        var second = cache.GetAsync(FirstKey, null, cancellationToken);
        gate.SetResult("done");

        await Assert.That(await first).IsEqualTo("done");
        await Assert.That(await second).IsEqualTo("done");
        await Assert.That(started).IsEqualTo(1);
    }

    /// <summary>Verifies that going over the size limit drops the least recently used value and releases it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAsync_OverSizeLimit_ReleasesLeastRecentlyUsed(CancellationToken cancellationToken)
    {
        var released = new List<string>();
        var cache = new AsyncMemoizingMRUCache<int, string>(new CountingCalculation().Function, TwoEntryCacheSize, released.Add);

        _ = await cache.GetAsync(FirstKey, null, cancellationToken);
        _ = await cache.GetAsync(SecondKey, null, cancellationToken);
        _ = await cache.GetAsync(FirstKey, null, cancellationToken);
        _ = await cache.GetAsync(ThirdKey, null, cancellationToken);

        await Assert.That(released).IsEquivalentTo(["value 2"]);
        await Assert.That(cache.TryGet(FirstKey, out _)).IsTrue();
        await Assert.That(cache.TryGet(SecondKey, out _)).IsFalse();
    }

    /// <summary>Verifies that a failed calculation is not cached, so the next call tries again.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAsync_CalculationFails_RetriesOnNextCall(CancellationToken cancellationToken)
    {
        var attempts = 0;
        var cache = new AsyncMemoizingMRUCache<int, string>(
            (_, _, _) =>
            {
                attempts++;
                return attempts == 1
                    ? Task.FromException<string>(new InvalidOperationException("first attempt fails"))
                    : Task.FromResult("recovered");
            },
            RoomyCacheSize);

        await Assert.That(async () => await cache.GetAsync(FirstKey, null, cancellationToken)).Throws<InvalidOperationException>();
        var value = await cache.GetAsync(FirstKey, null, cancellationToken);

        await Assert.That(value).IsEqualTo("recovered");
        await Assert.That(attempts).IsEqualTo(TwoCalculations);
    }

    /// <summary>Verifies that invalidating a key releases it and forces a new calculation.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Invalidate_CachedKey_ReleasesAndRecalculates(CancellationToken cancellationToken)
    {
        var released = new List<string>();
        var counter = new CountingCalculation();
        var cache = new AsyncMemoizingMRUCache<int, string>(counter.Function, RoomyCacheSize, released.Add);
        _ = await cache.GetAsync(FirstKey, null, cancellationToken);

        cache.Invalidate(FirstKey);
        _ = await cache.GetAsync(FirstKey, null, cancellationToken);

        await Assert.That(released).IsEquivalentTo([FirstValue]);
        await Assert.That(counter.Calls).IsEqualTo(TwoCalculations);
    }

    /// <summary>Verifies that invalidating everything empties the cache.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidateAll_CachedKeys_EmptiesCache(CancellationToken cancellationToken)
    {
        var cache = new AsyncMemoizingMRUCache<int, string>(new CountingCalculation().Function, RoomyCacheSize);
        _ = await cache.GetAsync(FirstKey, null, cancellationToken);
        _ = await cache.GetAsync(SecondKey, null, cancellationToken);

        cache.InvalidateAll();

        await Assert.That(cache.CachedValues()).IsEmpty();
    }

    /// <summary>Verifies that the context value reaches the calculation.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAsync_WithContext_PassesContextToCalculation(CancellationToken cancellationToken)
    {
        var cache = new AsyncMemoizingMRUCache<int, string>(static (key, context, _) => Task.FromResult($"{context}:{key}"), RoomyCacheSize);

        await Assert.That(await cache.GetAsync(ThirdKey, "ctx", cancellationToken)).IsEqualTo("ctx:3");
    }

    /// <summary>A calculation that returns <c>value {key}</c> and counts its calls.</summary>
    private sealed class CountingCalculation
    {
        /// <summary>Gets the number of calls so far.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the calculation in the shape the cache takes.</summary>
        public Func<int, object?, CancellationToken, Task<string>> Function => (key, _, _) => Calculate(key);

        /// <summary>Calculates a test value and counts the call.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The value for the key.</returns>
        private Task<string> Calculate(int key)
        {
            Calls++;
            return Task.FromResult($"value {key}");
        }
    }
}

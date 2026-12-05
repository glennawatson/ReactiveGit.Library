// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace ReactiveGit.Library.Core.Model;

/// <summary>A thread-safe cache that keeps the most recently used results of an asynchronous calculation.</summary>
/// <typeparam name="TParam">The cache key type.</typeparam>
/// <typeparam name="TVal">The cached value type.</typeparam>
[DebuggerDisplay("Count = {_cacheEntries.Count}, Max = {_maxCacheSize}")]
public sealed class AsyncMemoizingMRUCache<TParam, TVal>
    where TParam : notnull
{
    /// <summary>Calculates the value for a key that is not cached.</summary>
    private readonly Func<TParam, object?, CancellationToken, Task<TVal>> _calculationFunction;

    /// <summary>The most entries the cache keeps.</summary>
    private readonly int _maxCacheSize;

    /// <summary>Called with each finished value that leaves the cache.</summary>
    private readonly Action<TVal>? _releaseFunction;

    /// <summary>Guards the entry map and the recently used list, which always change together.</summary>
    private readonly Lock _gate = new();

    /// <summary>The cached tasks by key, with each key's node in the recently used list.</summary>
    private readonly Dictionary<TParam, (LinkedListNode<TParam> Node, Task<TVal> Value)> _cacheEntries = [];

    /// <summary>The keys from most to least recently used.</summary>
    private readonly LinkedList<TParam> _cacheMRUList = new();

    /// <summary>Initializes a new instance of the <see cref="AsyncMemoizingMRUCache{TParam, TVal}"/> class.</summary>
    /// <param name="calculationFunc">Calculates the value for a key.</param>
    /// <param name="maxSize">The most values to keep.</param>
    public AsyncMemoizingMRUCache(Func<TParam, object?, CancellationToken, Task<TVal>> calculationFunc, int maxSize)
        : this(calculationFunc, maxSize, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AsyncMemoizingMRUCache{TParam, TVal}"/> class.</summary>
    /// <param name="calculationFunc">Calculates the value for a key.</param>
    /// <param name="maxSize">The most values to keep.</param>
    /// <param name="onRelease">Called with each value that leaves the cache, or <see langword="null"/> for none.</param>
    public AsyncMemoizingMRUCache(Func<TParam, object?, CancellationToken, Task<TVal>> calculationFunc, int maxSize, Action<TVal>? onRelease)
    {
        ArgumentNullException.ThrowIfNull(calculationFunc);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSize);

        _calculationFunction = calculationFunc;
        _releaseFunction = onRelease;
        _maxCacheSize = maxSize;
    }

    /// <summary>Gets the values that have finished calculating.</summary>
    /// <returns>A snapshot of the cached values.</returns>
    public IReadOnlyList<TVal> CachedValues()
    {
        lock (_gate)
        {
            var values = new List<TVal>(_cacheEntries.Count);
            foreach (var entry in _cacheEntries.Values)
            {
                if (entry.Value.IsCompletedSuccessfully)
                {
                    values.Add(entry.Value.Result);
                }
            }

            return values;
        }
    }

    /// <summary>Gets the value for a key, calculating it when it is not cached.</summary>
    /// <param name="key">The key.</param>
    /// <param name="context">A value passed through to the calculation function.</param>
    /// <param name="cancellationToken">Cancels the calculation.</param>
    /// <returns>The cached or calculated value.</returns>
    public Task<TVal> GetAsync(TParam key, object? context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);

        Task<TVal> task;
        bool started;
        lock (_gate)
        {
            if (_cacheEntries.TryGetValue(key, out var found))
            {
                _cacheMRUList.Remove(found.Node);
                _cacheMRUList.AddFirst(found.Node);
                task = found.Value;
                started = false;
            }
            else
            {
                // Callers that ask for the same key while the first calculation runs share its task instead of starting another.
                task = _calculationFunction(key, context, cancellationToken);
                var node = _cacheMRUList.AddFirst(key);
                _cacheEntries[key] = (node, task);
                MaintainCache();
                started = true;
            }
        }

        if (started)
        {
            // A failed or cancelled calculation must not stay cached, otherwise every later caller gets the same failure.
            _ = task.ContinueWith(
                (completed, state) => ((AsyncMemoizingMRUCache<TParam, TVal>)state!).RemoveIfCurrent(key, completed),
                this,
                CancellationToken.None,
                TaskContinuationOptions.NotOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        return task;
    }

    /// <summary>Removes a key from the cache.</summary>
    /// <param name="key">The key to remove.</param>
    public void Invalidate(TParam key)
    {
        ArgumentNullException.ThrowIfNull(key);

        lock (_gate)
        {
            if (!_cacheEntries.Remove(key, out var removed))
            {
                return;
            }

            _cacheMRUList.Remove(removed.Node);
            Release(removed.Value);
        }
    }

    /// <summary>Removes every key from the cache.</summary>
    public void InvalidateAll()
    {
        lock (_gate)
        {
            foreach (var entry in _cacheEntries.Values)
            {
                Release(entry.Value);
            }

            _cacheEntries.Clear();
            _cacheMRUList.Clear();
        }
    }

    /// <summary>Gets a value when it is cached and has finished calculating.</summary>
    /// <param name="key">The key.</param>
    /// <param name="result">The cached value when found.</param>
    /// <returns><see langword="true"/> when a finished value was found.</returns>
    public bool TryGet(TParam key, out TVal? result)
    {
        ArgumentNullException.ThrowIfNull(key);

        lock (_gate)
        {
            if (_cacheEntries.TryGetValue(key, out var found) && found.Value.IsCompletedSuccessfully)
            {
                _cacheMRUList.Remove(found.Node);
                _cacheMRUList.AddFirst(found.Node);
                result = found.Value.Result;
                return true;
            }

            result = default;
            return false;
        }
    }

    /// <summary>Removes a key only when its cached task is still the one that finished, so a newer calculation stays.</summary>
    /// <param name="key">The key.</param>
    /// <param name="completed">The task that failed or was cancelled.</param>
    private void RemoveIfCurrent(TParam key, Task<TVal> completed)
    {
        lock (_gate)
        {
            if (_cacheEntries.TryGetValue(key, out var entry) && ReferenceEquals(entry.Value, completed))
            {
                _ = _cacheEntries.Remove(key);
                _cacheMRUList.Remove(entry.Node);
            }
        }
    }

    /// <summary>Drops the least recently used entries until the cache is within its size limit.</summary>
    private void MaintainCache()
    {
        while (_cacheMRUList.Count > _maxCacheSize)
        {
            var last = _cacheMRUList.Last!;
            _cacheMRUList.RemoveLast();
            if (_cacheEntries.Remove(last.Value, out var removed))
            {
                Release(removed.Value);
            }
        }
    }

    /// <summary>Calls the release function for a finished value.</summary>
    /// <param name="value">The task holding the value.</param>
    private void Release(Task<TVal> value)
    {
        if (_releaseFunction is not null && value.IsCompletedSuccessfully)
        {
            _releaseFunction(value.Result);
        }
    }
}

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.Core.ExtensionMethods;

/// <summary>Observable helpers for git operations.</summary>
public static class ObservableExtensions
{
    /// <summary>Extension members for <c>IObservable&lt;T&gt;</c>.</summary>
    /// <typeparam name="T">The source value type.</typeparam>
    /// <param name="source">The source sequence.</param>
    extension<T>(IObservable<T> source)
    {
        /// <summary>Ignores the values of a sequence and emits a single <see cref="RxVoid"/> when it completes.</summary>
        /// <returns>A sequence that emits once when the source completes, or fails when the source fails.</returns>
        public IObservable<RxVoid> WhenDone()
        {
            ArgumentNullException.ThrowIfNull(source);
            return source.IgnoreValues().Map(static _ => RxVoid.Default).Chain(Signal.Emit(RxVoid.Default));
        }
    }

    /// <summary>Extension members for <c>IObservable&lt;bool&gt;</c>.</summary>
    /// <param name="canCompleteObservable">The sequence whose first value decides whether to run an operation.</param>
    extension(IObservable<bool> canCompleteObservable)
    {
        /// <summary>Runs a follow-up operation only when the condition sequence produces <see langword="true"/>.</summary>
        /// <param name="toCompleteObservable">The operation to run.</param>
        /// <returns>A sequence that emits once after the operation completes, or completes without a value when the condition is <see langword="false"/>.</returns>
        public IObservable<RxVoid> CompleteIfTrue(IObservable<RxVoid> toCompleteObservable)
        {
            ArgumentNullException.ThrowIfNull(canCompleteObservable);
            ArgumentNullException.ThrowIfNull(toCompleteObservable);

            return canCompleteObservable
                .Take(1)
                .FlatMap(proceed => proceed ? toCompleteObservable.WhenDone() : Signal.None<RxVoid>());
        }
    }
}

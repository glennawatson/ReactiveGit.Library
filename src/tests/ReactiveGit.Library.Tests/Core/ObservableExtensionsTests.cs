// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.ExtensionMethods;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ReactiveGit.Library.Tests.Core;

/// <summary>Tests for <see cref="ReactiveGit.Library.Core.ExtensionMethods.ObservableExtensions"/>.</summary>
public class ObservableExtensionsTests
{
    /// <summary>The number of values the source emits before completing.</summary>
    private const int SourceValueCount = 3;

    /// <summary>A condition sequence that produces true twice.</summary>
    private static readonly bool[] TwoTrueValues = [true, true];

    /// <summary>Verifies that the values are dropped and one unit is emitted on completion.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WhenDone_SourceWithValues_EmitsSingleUnit(CancellationToken cancellationToken)
    {
        var results = await Signal.Sequence(1, SourceValueCount).WhenDone().CollectList().LastAsync(cancellationToken);

        await Assert.That(results).IsEquivalentTo([RxVoid.Default]);
    }

    /// <summary>Verifies that a failing source fails the result instead of emitting.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WhenDone_SourceFails_PropagatesError(CancellationToken cancellationToken)
    {
        var failing = Signal.Fail<int>(new InvalidOperationException("boom"));

        await Assert.That(async () => await failing.WhenDone().LastAsync(cancellationToken)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that a true condition runs the operation and emits once it finishes.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompleteIfTrue_ConditionTrue_RunsOperation(CancellationToken cancellationToken)
    {
        var ran = false;
        var operation = Signal.Lazy(() =>
        {
            ran = true;
            return Signal.Emit(RxVoid.Default);
        });

        var results = await Signal.Emit(true).CompleteIfTrue(operation).CollectList().LastAsync(cancellationToken);

        await Assert.That(ran).IsTrue();
        await Assert.That(results).Count().IsEqualTo(1);
    }

    /// <summary>Verifies that a false condition completes without running the operation.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompleteIfTrue_ConditionFalse_CompletesWithoutRunning(CancellationToken cancellationToken)
    {
        var ran = false;
        var operation = Signal.Lazy(() =>
        {
            ran = true;
            return Signal.Emit(RxVoid.Default);
        });

        var results = await Signal.Emit(false).CompleteIfTrue(operation).CollectList().LastAsync(cancellationToken);

        await Assert.That(ran).IsFalse();
        await Assert.That(results).IsEmpty();
    }

    /// <summary>Verifies that only the first condition value decides, so a later value cannot run the operation twice.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompleteIfTrue_SeveralConditionValues_UsesFirstOnly(CancellationToken cancellationToken)
    {
        var runs = 0;
        var operation = Signal.Lazy(() =>
        {
            runs++;
            return Signal.Emit(RxVoid.Default);
        });

        _ = await TwoTrueValues.ToObservable(cancellationToken).CompleteIfTrue(operation).CollectList().LastAsync(cancellationToken);

        await Assert.That(runs).IsEqualTo(1);
    }
}

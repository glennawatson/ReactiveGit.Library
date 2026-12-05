// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.Core.ExtensionMethods;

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
        var results = await Observable.Range(1, SourceValueCount).WhenDone().ToList().ToTask(cancellationToken);

        await Assert.That(results).IsEquivalentTo([Unit.Default]);
    }

    /// <summary>Verifies that a failing source fails the result instead of emitting.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WhenDone_SourceFails_PropagatesError(CancellationToken cancellationToken)
    {
        var failing = Observable.Throw<int>(new InvalidOperationException("boom"));

        await Assert.That(async () => await failing.WhenDone().ToTask(cancellationToken)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that a true condition runs the operation and emits once it finishes.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompleteIfTrue_ConditionTrue_RunsOperation(CancellationToken cancellationToken)
    {
        var ran = false;
        var operation = Observable.Defer(() =>
        {
            ran = true;
            return Observable.Return(Unit.Default);
        });

        var results = await Observable.Return(true).CompleteIfTrue(operation).ToList().ToTask(cancellationToken);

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
        var operation = Observable.Defer(() =>
        {
            ran = true;
            return Observable.Return(Unit.Default);
        });

        var results = await Observable.Return(false).CompleteIfTrue(operation).ToList().ToTask(cancellationToken);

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
        var operation = Observable.Defer(() =>
        {
            runs++;
            return Observable.Return(Unit.Default);
        });

        _ = await TwoTrueValues.ToObservable().CompleteIfTrue(operation).ToList().ToTask(cancellationToken);

        await Assert.That(runs).IsEqualTo(1);
    }
}

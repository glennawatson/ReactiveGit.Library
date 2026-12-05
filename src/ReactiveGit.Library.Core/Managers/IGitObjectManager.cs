// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveGit.Library.Core.Model;
using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Resets to and checks out git objects.</summary>
public interface IGitObjectManager
{
    /// <summary>Resets the current branch to an object.</summary>
    /// <param name="gitObject">The object to reset to.</param>
    /// <param name="resetMode">How the index and working tree are treated.</param>
    /// <returns>A sequence that emits once when the reset completes.</returns>
    IObservable<RxVoid> Reset(IGitIdObject gitObject, ResetMode resetMode);

    /// <summary>Checks out an object, which detaches <c>HEAD</c>.</summary>
    /// <param name="gitObject">The object to check out.</param>
    /// <param name="force">Whether to discard local changes that would block the checkout.</param>
    /// <returns>A sequence that emits once when the checkout completes.</returns>
    IObservable<RxVoid> Checkout(IGitIdObject gitObject, bool force);
}

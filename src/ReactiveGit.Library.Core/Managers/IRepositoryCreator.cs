// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;

namespace ReactiveGit.Library.Core.Managers;

/// <summary>Creates repositories.</summary>
public interface IRepositoryCreator
{
    /// <summary>Creates a repository in an existing empty directory.</summary>
    /// <param name="directoryPath">The directory.</param>
    /// <returns>A sequence that emits once when the repository is created.</returns>
    IObservable<RxVoid> CreateRepository(string directoryPath);
}

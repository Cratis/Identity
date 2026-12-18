// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Protocol.Stores;

namespace Cratis.Identity.Resources.Serving;

/// <summary>The scopes registered while Cratis Identity runs, as the protocol scope store serves them.</summary>
internal interface IRegisteredScopes
{
    /// <summary>Gets active registered scopes from the last refresh while that snapshot is fresh.</summary>
    IReadOnlyList<ResourceScope> Scopes { get; }

    /// <summary>Reads the resource registrations and replaces what is served.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Awaitable task.</returns>
    Task Refresh(CancellationToken cancellationToken = default);
}

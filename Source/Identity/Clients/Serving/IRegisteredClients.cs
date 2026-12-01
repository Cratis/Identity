// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Cratis.Identity.Protocol.Stores;

namespace Cratis.Identity.Clients.Serving;

/// <summary>The clients registered while Cratis Identity runs, as the protocol endpoints serve them.</summary>
internal interface IRegisteredClients
{
    /// <summary>Gets the active registered clients from the last refresh while that snapshot is fresh.</summary>
    IReadOnlyList<ClientApplication> Applications { get; }

    /// <summary>Checks that the runtime application still covers its committed registration changes.</summary>
    /// <param name="application">The application selected for this request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the application can be used.</returns>
    Task<bool> Verify(ClientApplication application, CancellationToken cancellationToken);

    /// <summary>Reads the registrations again and replaces what is served.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Awaitable task.</returns>
    Task Refresh(CancellationToken cancellationToken = default);
}

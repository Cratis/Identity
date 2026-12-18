// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients;
using Cratis.Identity.Resources;

namespace Cratis.Identity.Protocol.Stores;

/// <summary>Snapshots the configured descriptors for the read-only protocol stores.</summary>
/// <param name="clients">The declared client descriptors.</param>
/// <param name="resources">The configured resource catalog.</param>
internal sealed class ConfigurationProtocolCatalog(ClientDescriptors clients, IResourceCatalog resources) : IProtocolCatalog
{
    /// <inheritdoc/>
    public IReadOnlyList<ClientApplication> Applications { get; } = clients.All().Select(_ => new ClientApplication(_)).ToList().AsReadOnly();

    /// <inheritdoc/>
    public IReadOnlyList<ResourceScope> Scopes { get; } = ScopeDescriptors.Group(resources.All
        .SelectMany(resource => resource.Scopes.Select(scope => (resource.Audience, scope.Name, (string?)scope.Description))));
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Identities;
using Cratis.Execution;
using Cratis.Serialization;

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// Gives access control the Chronicle client to read and write the event stores of the products with.
/// </summary>
/// <remarks>
/// A product names the properties of its events the way it chose, and the products of Cratis choose camelCase. Chronicle refuses
/// an event type whose schema differs from the registered one at the same generation, so a host whose own client names them
/// another way (the default) cannot register the events of access control in the store of a product, nor read what the product
/// recorded. The naming a client applies is private to it, and the policy registered in the container need not be the one the
/// client was built with, so the stores of the products are always read and written with a client of its own that names them in
/// camelCase. The event store of the host itself keeps the naming it was created with. It registers only the events of access control
/// (<see cref="AccessControlArtifacts"/>), never the others the host discovers.
/// </remarks>
/// <param name="own">The Chronicle client of the host.</param>
/// <param name="services">The service provider of the host.</param>
public sealed class ProductChronicle(IChronicleClient own, IServiceProvider services)
{
    readonly Lazy<IChronicleClient> _client = new(() => For(own, services), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Gets the Chronicle client to use for the event stores of the products.
    /// </summary>
    public IChronicleClient Client => _client.Value;

    static ChronicleClient For(IChronicleClient own, IServiceProvider services)
    {
        return new ChronicleClient(
            own.Options,
            new AccessControlArtifacts(services.GetService(typeof(IClientArtifactsProvider)) as IClientArtifactsProvider ?? DefaultClientArtifactsProvider.Default),
            services,
            services.GetService(typeof(IIdentityProvider)) as IIdentityProvider,
            services.GetService(typeof(ICorrelationIdAccessor)) as ICorrelationIdAccessor,
            services.GetService(typeof(IEventStoreNamespaceResolver)) as IEventStoreNamespaceResolver,
            services.GetService(typeof(ILoggerFactory)) as ILoggerFactory,
            new CamelCaseNamingPolicy());
    }
}

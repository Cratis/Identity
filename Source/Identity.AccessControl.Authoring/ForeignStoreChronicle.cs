// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events.Migrations;
using Cratis.Chronicle.Identities;
using Cratis.Execution;
using Cratis.Serialization;
using Microsoft.Extensions.Logging;

namespace Cratis.Identity.AccessControl.Authoring;

/// <summary>
/// Gives access control a Chronicle client for an event store that another component owns (a lobby of Ante, the store of Box
/// Office), which registers only the event types access control reads from it.
/// </summary>
/// <remarks>
/// Such a store belongs to its owner, which names the properties of its events in camelCase. Chronicle refuses an event type whose
/// schema differs from the registered one at the same generation, so a client that names them another way (the default), or that
/// registers every event type the host discovers, cannot connect to it and a difference in an event access control does not read
/// would keep it from connecting. This one names them in camelCase and registers the given event types with their migrators, and
/// nothing else.
/// </remarks>
/// <param name="own">The Chronicle client of the host.</param>
/// <param name="services">The service provider of the host.</param>
/// <param name="eventTypes">The event types to register.</param>
public sealed class ForeignStoreChronicle(IChronicleClient own, IServiceProvider services, IReadOnlyList<Type> eventTypes)
{
    readonly Lazy<IChronicleClient> _client = new(() => Build(own, services, eventTypes), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Gets the Chronicle client to use for the event store.
    /// </summary>
    public IChronicleClient Client => _client.Value;

    static ChronicleClient Build(IChronicleClient own, IServiceProvider services, IReadOnlyList<Type> eventTypes) =>
        new(
            own.Options,
            new EventTypesOnly(services.GetService(typeof(IClientArtifactsProvider)) as IClientArtifactsProvider ?? DefaultClientArtifactsProvider.Default, eventTypes),
            services,
            services.GetService(typeof(IIdentityProvider)) as IIdentityProvider,
            services.GetService(typeof(ICorrelationIdAccessor)) as ICorrelationIdAccessor,
            services.GetService(typeof(IEventStoreNamespaceResolver)) as IEventStoreNamespaceResolver,
            services.GetService(typeof(ILoggerFactory)) as ILoggerFactory,
            new CamelCaseNamingPolicy());

    sealed class EventTypesOnly(IClientArtifactsProvider inner, IReadOnlyList<Type> eventTypes) : IClientArtifactsProvider
    {
        public IEnumerable<Type> EventTypes => inner.EventTypes.Where(eventTypes.Contains).ToArray();

        public IEnumerable<Type> Projections => [];

        public IEnumerable<Type> ModelBoundProjections => [];

        public IEnumerable<Type> Reactors => [];

        public IEnumerable<Type> ReadModelReactors => [];

        public IEnumerable<Type> Reducers => [];

        public IEnumerable<Type> ReactorMiddlewares => [];

        public IEnumerable<Type> ComplianceForTypesProviders => inner.ComplianceForTypesProviders;

        public IEnumerable<Type> ComplianceForPropertiesProviders => inner.ComplianceForPropertiesProviders;

        public IEnumerable<Type> AdditionalEventInformationProviders => inner.AdditionalEventInformationProviders;

        public IEnumerable<Type> ConstraintTypes => [];

        public IEnumerable<Type> UniqueConstraints => [];

        public IEnumerable<Type> UniqueEventTypeConstraints => [];

        public IEnumerable<Type> RemoveConstraintEventTypes => [];

        public IEnumerable<Type> EventTypeMigrators => inner.EventTypeMigrators.Where(Migrates).ToArray();

        public IEnumerable<Type> EventSeeders => [];

        bool Migrates(Type migrator) => migrator.GetInterfaces().Any(@interface =>
            @interface.IsGenericType &&
            @interface.GetGenericTypeDefinition() == typeof(IEventTypeMigrationFor<>) &&
            eventTypes.Contains(@interface.GetGenericArguments()[0]));
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using Cratis.Chronicle.EventSequences;
using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.Holding;
using Cratis.Identity.AccessControl.Receiving;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Represents an implementation of <see cref="IAccessControlRecords"/> that reads the decisions recorded in a product's
/// event store and folds them, and reads the latest declaration of the product's environment from its outbox.
/// </summary>
/// <remarks>
/// The decisions are read on every call, so a recorded decision takes effect on the next request. The declaration is kept
/// for <see cref="AccessControlOptions.DeclarationCacheDuration"/>.
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="options">The access control options.</param>
/// <param name="time">The clock.</param>
public class AccessControlRecords(IChronicleClient client, IOptionsMonitor<AccessControlOptions> options, TimeProvider time) : IAccessControlRecords
{
    readonly ConcurrentDictionary<Guid, (DateTimeOffset ReadAt, IReadOnlyList<DeclaredRole> Roles)> _declarations = new();

    /// <inheritdoc/>
    public async Task<TenantAccess> Tenant(AccessControlProductOptions product, TenantId tenant, CancellationToken cancellationToken = default)
    {
        var store = await Store(product, EventStoreNamespaceName.Default, cancellationToken);
        var @namespace = (await store.GetNamespaces(cancellationToken)).FirstOrDefault(candidate => string.Equals(candidate.Value, tenant.Value, StringComparison.Ordinal));
        if (@namespace is null)
        {
            return TenantAccess.Empty(Product(product));
        }

        var tenantStore = await Store(product, @namespace, cancellationToken);
        return TenantAccess.Of(Product(product), await Decisions(tenantStore, tenantStore.EventLog, product, ReceivedDecisions.AboutTenants));
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<TenantId>> Tenants(AccessControlProductOptions product, CancellationToken cancellationToken = default)
    {
        var store = await Store(product, EventStoreNamespaceName.Default, cancellationToken);
        return [.. (await store.GetNamespaces(cancellationToken))
            .Where(candidate => candidate != EventStoreNamespaceName.Default)
            .Select(candidate => new TenantId(candidate.Value))
            .OrderBy(tenant => tenant.Value, StringComparer.Ordinal)];
    }

    /// <inheritdoc/>
    public async Task<MachineAccess> Machines(AccessControlProductOptions product, CancellationToken cancellationToken = default)
    {
        var store = await Store(product, EventStoreNamespaceName.Default, cancellationToken);
        return MachineAccess.Of(Product(product), await Decisions(store, store.EventLog, product, ReceivedDecisions.AboutMachines));
    }

    /// <inheritdoc/>
    public async Task<ProductOwnership> Ownership(AccessControlProductOptions product, CancellationToken cancellationToken = default)
    {
        var store = await Store(product, EventStoreNamespaceName.Default, cancellationToken);
        var decided = (await Decisions(store, store.EventLog, product, ReceivedDecisions.AboutProduct))
            .Select(ReceivedDecisions.PublicOf)
            .OfType<ProductOwnerSet>()
            .Aggregate((ProductOwnerSet?)null, (newest, next) => newest is null || next.DecidedAt >= newest.DecidedAt ? next : newest);
        return decided is null ? new(product.Owner() ?? TenantId.NotSet, product.OwnerMembersMayEnterAnyTenant) : ProductOwnership.Of(decided);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<DeclaredRole>> DeclaredRoles(AccessControlProductOptions product, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        if (_declarations.TryGetValue(product.Product, out var cached) && now - cached.ReadAt < options.CurrentValue.DeclarationCacheDuration)
        {
            return cached.Roles;
        }

        var store = await Store(product, EventStoreNamespaceName.Default, cancellationToken);
        var declarations = await Decisions(store, store.GetEventSequence(EventSequenceId.Outbox), product, [typeof(AccessControlDeclared)]);
        var roles = LatestIn(declarations, product.EnvironmentOrDefault())?.Roles ?? [];
        _declarations[product.Product] = (now, roles);
        return roles;
    }

    /// <summary>
    /// Gets the latest declaration a product reported from an environment.
    /// </summary>
    /// <param name="declarations">The declarations, in the order they were reported.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The latest declaration of the environment, or <see langword="null"/>.</returns>
    internal static AccessControlDeclared? LatestIn(IEnumerable<object> declarations, string environment) =>
        declarations.OfType<AccessControlDeclared>().LastOrDefault(declaration => string.Equals(declaration.Environment, environment, StringComparison.Ordinal));

    static string Product(AccessControlProductOptions product) => product.Product.ToString("D");

    static async Task<IEnumerable<object>> Decisions(IEventStore store, IEventSequence sequence, AccessControlProductOptions product, IEnumerable<Type> types)
    {
        var events = await sequence.GetForEventSourceIdAndEventTypes(
            new EventSourceId(Product(product)),
            [.. types.Select(store.EventTypes.GetEventTypeFor)]);
        return events.OrderBy(appended => appended.Context.SequenceNumber.Value).Select(appended => appended.Content);
    }

    Task<IEventStore> Store(AccessControlProductOptions product, EventStoreNamespaceName @namespace, CancellationToken cancellationToken) =>
        client.GetEventStore(product.EventStore, @namespace, RegistrationMode.EventTypesOnly).WaitAsync(cancellationToken);
}

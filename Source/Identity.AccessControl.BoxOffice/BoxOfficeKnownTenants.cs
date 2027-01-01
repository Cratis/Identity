// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Authoring.Tenancy;
using Cratis.Identity.AccessControl.Contracts;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// Represents an implementation of <see cref="IKnownTenants"/> that knows the tenants Box Office registers: it reads the
/// tenant events in the outbox of each configured store and folds them with <see cref="BoxOfficeTenants"/>.
/// </summary>
/// <remarks>
/// A product that no tenant event is addressed to has no known tenants, so a decision about any of its tenants is refused.
/// The tenants are kept for <see cref="AccessControlBoxOfficeOptions.CacheDuration"/>, so a newly registered tenant is known
/// within that time.
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="services">The service provider, which the client of the stores is made from.</param>
/// <param name="options">The Box Office tenant source options.</param>
/// <param name="time">The clock.</param>
public sealed class BoxOfficeKnownTenants(IChronicleClient client, IServiceProvider services, IOptions<AccessControlBoxOfficeOptions> options, TimeProvider time) : IKnownTenants, IDisposable
{
    readonly SemaphoreSlim _reading = new(1, 1);
    readonly Lazy<IChronicleClient> _storeClient = new(() => new ForeignStoreChronicle(client, services, BoxOfficeTenants.Events).Client);
    (DateTimeOffset ReadAt, IReadOnlyDictionary<Guid, IReadOnlySet<TenantId>> Tenants)? _cache;

    /// <inheritdoc/>
    public async Task<bool> Exists(AccessControlProductId product, TenantId tenant, CancellationToken cancellationToken = default) =>
        !string.IsNullOrWhiteSpace(tenant.Value) && (await Tenants(cancellationToken)).TryGetValue(product.Value, out var known) && known.Contains(tenant);

    /// <inheritdoc/>
    public async Task<IEnumerable<TenantId>> All(AccessControlProductId product, CancellationToken cancellationToken = default) =>
        (await Tenants(cancellationToken)).TryGetValue(product.Value, out var known)
            ? [.. known.OrderBy(tenant => tenant.Value, StringComparer.Ordinal)]
            : [];

    /// <inheritdoc/>
    public void Dispose() => _reading.Dispose();

    async Task<IReadOnlyDictionary<Guid, IReadOnlySet<TenantId>>> Tenants(CancellationToken cancellationToken)
    {
        await _reading.WaitAsync(cancellationToken);
        try
        {
            var now = time.GetUtcNow();
            if (_cache is { } cached && now - cached.ReadAt < options.Value.CacheDuration)
            {
                return cached.Tenants;
            }

            var events = new List<(object Event, EventContext Context)>();
            foreach (var store in options.Value.StoresOrDefault())
            {
                var eventStore = await _storeClient.Value.GetEventStore(store, EventStoreNamespaceName.Default, RegistrationMode.EventTypesOnly).WaitAsync(cancellationToken);
                var appended = await eventStore.GetEventSequence(EventSequenceId.Outbox).GetFromSequenceNumber(
                    EventSequenceNumber.First,
                    filterEventTypes: [.. BoxOfficeTenants.Events.Select(eventStore.EventTypes.GetEventTypeFor)]);
                events.AddRange(appended.Select(@event => (@event.Content, @event.Context)));
            }

            var tenants = BoxOfficeTenants.Fold(events);
            _cache = (now, tenants);
            return tenants;
        }
        finally
        {
            _reading.Release();
        }
    }
}

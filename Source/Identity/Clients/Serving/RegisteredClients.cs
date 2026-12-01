// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Realm;

namespace Cratis.Identity.Clients.Serving;

/// <summary>
/// Serves the clients registered through the registration commands, kept as a snapshot that is replaced whole, so a request
/// never sees a half-updated list.
/// </summary>
/// <param name="services">Resolves the realm's Chronicle services when refreshing or verifying runtime clients.</param>
/// <param name="descriptors">The clients the configuration declares, which a registered client may not reuse the id of.</param>
/// <param name="logger">The logger.</param>
/// <param name="time">The clock used to bound snapshot freshness.</param>
internal sealed partial class RegisteredClients(IServiceProvider services, ClientDescriptors descriptors, ILogger<RegisteredClients> logger, TimeProvider? time = null) : IRegisteredClients
{
    readonly TimeProvider _time = time ?? TimeProvider.System;
    Snapshot? _snapshot;

    /// <inheritdoc/>
    public IReadOnlyList<ClientApplication> Applications =>
        Volatile.Read(ref _snapshot) is { } snapshot && IsFresh(snapshot.ReadStarted) ? snapshot.Applications : [];

    /// <inheritdoc/>
    public async Task<bool> Verify(ClientApplication application, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = Volatile.Read(ref _snapshot);
        try
        {
            using var realm = IdentityRealmScope.Begin();
            await using var scope = services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
            if (await CoversCommittedChange(store, application.Registration!, RegistrationEventTypes(store)))
            {
                return true;
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Unavailable is not evidence that this registration still covers the committed state.
        }

        // Do not discard a newer snapshot that did not supply the rejected application.
        if (snapshot?.Applications.Contains(application) is true)
        {
            Interlocked.CompareExchange(ref _snapshot, null, snapshot);
        }

        RenewalSkipped(logger);
        return false;
    }

    /// <inheritdoc/>
    public async Task Refresh(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var readStarted = _time.GetTimestamp();
        using var realm = IdentityRealmScope.Begin();
        await using var scope = services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
        var readModels = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var registrations = await readModels.GetInstances<ClientRegistration>();
        var retired = await RetiredRegistrations(store);
        var active = registrations.Where(registration => !registration.Retired && !retired.Contains(registration.Id)).ToArray();
        if (!await CoversCommittedChanges(store, active, cancellationToken))
        {
            Volatile.Write(ref _snapshot, null);
            RenewalSkipped(logger);
            return;
        }

        var reserved = descriptors.All().Select(descriptor => descriptor.ClientId).ToHashSet(StringComparer.Ordinal);
        var applications = Serve(active, reserved, logger).ToImmutableArray();
        cancellationToken.ThrowIfCancellationRequested();
        if (IsFresh(readStarted))
        {
            Volatile.Write(ref _snapshot, new Snapshot(applications, readStarted));
        }
        else
        {
            RenewalSkipped(logger);
        }
    }

    /// <summary>Chooses which registrations are served.</summary>
    /// <param name="registrations">Every registration.</param>
    /// <param name="reserved">The client ids the configuration already declares.</param>
    /// <param name="logger">The logger.</param>
    /// <returns>The retired ones left out, and any that cannot be served left out with a log line.</returns>
    internal static IReadOnlyList<ClientApplication> Serve(IEnumerable<ClientRegistration> registrations, ISet<string?> reserved, ILogger logger)
    {
        var served = new List<ClientApplication>();
        foreach (var registration in registrations.Where(registration => registration is { Retired: false, ClientId: not null }))
        {
            if (reserved.Contains(registration.ClientId!.Value))
            {
                ClientIdReserved(logger, registration.Id);
                continue;
            }

            try
            {
                served.Add(new(RegisteredClientDescriptors.For(registration), registration));
            }
            catch (InvalidOperationException exception)
            {
                NotServed(logger, registration.Id, exception);
            }
        }

        return served.AsReadOnly();
    }

    static EventType[] RegistrationEventTypes(IEventStore store) =>
    [
        store.EventTypes.GetEventTypeFor(typeof(ClientRegistered)),
        store.EventTypes.GetEventTypeFor(typeof(ClientRedirectUrisChanged)),
        store.EventTypes.GetEventTypeFor(typeof(ClientSecretRotated)),
        store.EventTypes.GetEventTypeFor(typeof(ClientRetired))
    ];

    static async Task<bool> CoversCommittedChanges(IEventStore store, IEnumerable<ClientRegistration> registrations, CancellationToken cancellationToken)
    {
        var relevantTypes = RegistrationEventTypes(store);

        // Check each row against its own committed tail after reading it; another partition's progress cannot vouch for it.
        foreach (var registration in registrations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await CoversCommittedChange(store, registration, relevantTypes))
            {
                return false;
            }
        }

        return true;
    }

    static async Task<bool> CoversCommittedChange(IEventStore store, ClientRegistration registration, EventType[] relevantTypes)
    {
        var tail = await store.EventLog.GetTailSequenceNumber(registration.Id, filterEventTypes: relevantTypes);
        return tail.IsActualValue && tail.Value == registration.LastAppliedSequenceNumber;
    }

    static async Task<HashSet<Guid>> RetiredRegistrations(IEventStore store)
    {
        // Materialized registrations may lag. Exclude retirements from the event log before renewing the snapshot.
        var retirementType = store.EventTypes.GetEventTypeFor(typeof(ClientRetired));
        var retirements = await store.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: [retirementType]);
        return retirements.Select(retirement => Guid.Parse(retirement.Context.EventSourceId.Value)).ToHashSet();
    }

    [LoggerMessage(LogLevel.Warning, "The registered client snapshot was not renewed because its freshness could not be verified")]
    static partial void RenewalSkipped(ILogger logger);

    [LoggerMessage(LogLevel.Error, "Registered client {Registration} is not served: it cannot be described as a protocol client")]
    static partial void NotServed(ILogger logger, Guid registration, Exception exception);

    [LoggerMessage(LogLevel.Error, "Registered client {Registration} is not served: its client id is declared by the configuration")]
    static partial void ClientIdReserved(ILogger logger, Guid registration);

    bool IsFresh(long readStarted) => _time.GetElapsedTime(readStarted) < RegisteredClientsRefresher.SnapshotLifetime;

    sealed record Snapshot(ImmutableArray<ClientApplication> Applications, long ReadStarted);
}

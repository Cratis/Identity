// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Observation;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Reducers;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Realm;

namespace Cratis.Identity.Clients.Serving;

/// <summary>
/// Serves the clients registered through the registration commands, kept as a snapshot that is replaced whole, so a request
/// never sees a half-updated list.
/// </summary>
/// <param name="services">Resolves what reads the client registrations when a refresh runs, so the protocol endpoints can be composed without a Chronicle connection.</param>
/// <param name="descriptors">The clients the configuration declares, which a registered client may not reuse the id of.</param>
/// <param name="logger">The logger.</param>
/// <param name="time">The clock used to bound snapshot freshness.</param>
internal sealed partial class RegisteredClients(IServiceProvider services, ClientDescriptors descriptors, ILogger<RegisteredClients> logger, TimeProvider? time = null) : IRegisteredClients
{
    readonly TimeProvider _time = time ?? TimeProvider.System;
    volatile Snapshot? _snapshot;

    /// <inheritdoc/>
    public IReadOnlyList<ClientApplication> Applications =>
        _snapshot is { } snapshot && IsFresh(snapshot.ReadStarted) ? snapshot.Applications : [];

    /// <inheritdoc/>
    public async Task Refresh(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var readStarted = _time.GetTimestamp();
        using var realm = IdentityRealmScope.Begin();
        await using var scope = services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
        var state = await store.Reducers.GetStateFor<ClientRegistrationReducer>();

        // LastHandled is a maximum. A failed partition can leave an older row behind it and recover after the row read.
        if ((await store.Reducers.GetFailedPartitionsFor<ClientRegistrationReducer>()).Any())
        {
            return;
        }

        var readModels = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var registrations = await readModels.GetInstances<ClientRegistration>();
        if (!await CoversCommittedChanges(store, state))
        {
            return;
        }

        var retired = await RetiredRegistrations(store);
        var reserved = descriptors.All().Select(descriptor => descriptor.ClientId).ToHashSet(StringComparer.Ordinal);
        var applications = Serve(registrations.Where(registration => !retired.Contains(registration.Id)), reserved, logger).ToImmutableArray();
        cancellationToken.ThrowIfCancellationRequested();
        if (IsFresh(readStarted))
        {
            _snapshot = new(applications, readStarted);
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

    static async Task<bool> CoversCommittedChanges(IEventStore store, ReducerState state)
    {
        var redirectType = store.EventTypes.GetEventTypeFor(typeof(ClientRedirectUrisChanged));
        var rotationType = store.EventTypes.GetEventTypeFor(typeof(ClientSecretRotated));

        // Use progress from before reading the rows and a tail from after. Newer progress cannot vouch for older rows.
        var tail = await store.EventLog.GetTailSequenceNumber(filterEventTypes: [redirectType, rotationType]);
        var lastHandled = state.LastHandledEventSequenceNumber;
        return state.RunningState == ObserverRunningState.Active &&
            (tail.IsUnavailable || (tail.IsActualValue && lastHandled.IsActualValue && lastHandled.Value >= tail.Value)) &&
            !(await store.Reducers.GetFailedPartitionsFor<ClientRegistrationReducer>()).Any() &&
            state == await store.Reducers.GetStateFor<ClientRegistrationReducer>();
    }

    static async Task<HashSet<Guid>> RetiredRegistrations(IEventStore store)
    {
        // Materialized registrations may lag. Exclude retirements from the event log before renewing the snapshot.
        var retirementType = store.EventTypes.GetEventTypeFor(typeof(ClientRetired));
        var retirements = await store.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: [retirementType]);
        return retirements.Select(retirement => Guid.Parse(retirement.Context.EventSourceId.Value)).ToHashSet();
    }

    [LoggerMessage(LogLevel.Error, "Registered client {Registration} is not served: it cannot be described as a protocol client")]
    static partial void NotServed(ILogger logger, Guid registration, Exception exception);

    [LoggerMessage(LogLevel.Error, "Registered client {Registration} is not served: its client id is declared by the configuration")]
    static partial void ClientIdReserved(ILogger logger, Guid registration);

    bool IsFresh(long readStarted) => _time.GetElapsedTime(readStarted) < RegisteredClientsRefresher.SnapshotLifetime;

    sealed record Snapshot(ImmutableArray<ClientApplication> Applications, long ReadStarted);
}

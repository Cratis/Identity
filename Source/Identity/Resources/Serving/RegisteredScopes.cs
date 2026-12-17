// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Contracts.Resources.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Realm;

namespace Cratis.Identity.Resources.Serving;

/// <summary>Serves registered scope descriptors from a whole, time-bounded snapshot, not as grant policy.</summary>
/// <param name="services">Resolves the realm's Chronicle services for a refresh.</param>
/// <param name="configured">The configured resources, whose scope names take precedence.</param>
/// <param name="logger">The logger.</param>
/// <param name="time">The clock used to bound snapshot freshness.</param>
internal sealed partial class RegisteredScopes(IServiceProvider services, IResourceCatalog configured, ILogger<RegisteredScopes> logger, TimeProvider? time = null) : IRegisteredScopes
{
    readonly TimeProvider _time = time ?? TimeProvider.System;
    Snapshot? _snapshot;

    /// <inheritdoc/>
    public IReadOnlyList<ResourceScope> Scopes =>
        Volatile.Read(ref _snapshot) is { } snapshot && IsFresh(snapshot.ReadStarted) ? snapshot.Scopes : [];

    /// <inheritdoc/>
    public async Task Refresh(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var readStarted = _time.GetTimestamp();
        using var realm = IdentityRealmScope.Begin();
        await using var scope = services.CreateAsyncScope();
        var readModels = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
        var registrations = await readModels.GetInstances<ResourceRegistration>();
        var retired = await ReadRetirements(store);
        var configuredNames = configured.All.SelectMany(resource => resource.Scopes).Select(scope => scope.Name).ToHashSet(StringComparer.Ordinal);
        var scopes = Serve(registrations, retired, configuredNames, logger);
        cancellationToken.ThrowIfCancellationRequested();
        if (IsFresh(readStarted))
        {
            Volatile.Write(ref _snapshot, new Snapshot(scopes, readStarted));
        }
        else
        {
            RenewalSkipped(logger);
        }
    }

    /// <summary>Chooses which registered scope descriptors are served.</summary>
    /// <param name="registrations">The resource registration rows.</param>
    /// <param name="retired">The resource and scope pairs retired in the event log.</param>
    /// <param name="configuredNames">The scope names the configuration already declares.</param>
    /// <param name="logger">The logger.</param>
    /// <returns>The active, non-colliding scope descriptors.</returns>
    internal static IReadOnlyList<ResourceScope> Serve(IEnumerable<ResourceRegistration> registrations, ISet<(Guid, string)> retired, ISet<string> configuredNames, ILogger logger)
    {
        // A retirement applies only to the resource stream it was recorded on, not to every audience with that scope.
        var overlaid = registrations.Select(resource => resource with
        {
            Scopes = resource.Scopes.Select(scope => retired.Contains((resource.Id.Value, scope.ScopeName)) ? scope with { Retired = true } : scope).ToArray()
        });
        var served = new List<ResourceScope>();
        foreach (var scope in EventBackedScopes.From(overlaid))
        {
            if (configuredNames.Contains(scope.Name))
            {
                ScopeNameReserved(logger, scope.Name);
                continue;
            }

            served.Add(scope);
        }

        return served.AsReadOnly();
    }

    static async Task<HashSet<(Guid, string)>> ReadRetirements(IEventStore store)
    {
        // The read model may lag behind a durable retirement.
        var retirementType = store.EventTypes.GetEventTypeFor(typeof(ResourceScopeRetirementRecorded));
        var retirements = await store.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: [retirementType]);
        var retired = new HashSet<(Guid, string)>();
        foreach (var retirement in retirements)
        {
            if (retirement.Content is ResourceScopeRetirementRecorded recorded)
            {
                retired.Add((Guid.Parse(retirement.Context.EventSourceId.Value), recorded.ScopeName));
            }
        }

        return retired;
    }

    [LoggerMessage(LogLevel.Error, "Registered scope {ScopeName} is not served: its name is declared by the configuration")]
    static partial void ScopeNameReserved(ILogger logger, string scopeName);

    [LoggerMessage(LogLevel.Warning, "The registered scope snapshot was not renewed because its freshness could not be verified")]
    static partial void RenewalSkipped(ILogger logger);

    bool IsFresh(long readStarted) => _time.GetElapsedTime(readStarted) < RegisteredScopesRefresher.SnapshotLifetime;

    sealed record Snapshot(IReadOnlyList<ResourceScope> Scopes, long ReadStarted);
}

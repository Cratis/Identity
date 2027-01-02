// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Identities;
using Cratis.Chronicle.Imports;
using Cratis.Execution;
using Cratis.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// Copies the events of the event store a host used to keep its work in into the event store it keeps it in now, so the host can
/// change how the properties of its events are named without losing what it holds.
/// </summary>
/// <remarks>
/// Chronicle refuses an event type registered again with a schema that differs, so a store that was created with one naming cannot
/// be given another. The host reads the events of the old store the way that store names them (<see cref="SourceNamingKey"/>), which turns them into the events the
/// host is made of, and imports them into the new store, which names them the way the host is configured to. Nothing is converted
/// by hand, and the old store is never written to. The import keeps when each event occurred, who caused it and which event source
/// it is for, and it is one unit: either every event arrives or none does. A store that already holds events is never imported into,
/// so the migration runs once. The position an event had in the old store is kept as where it came from.
/// </remarks>
/// <param name="own">The Chronicle client of the host, configured with the naming it has now.</param>
/// <param name="target">The event store the events are copied into.</param>
/// <param name="services">The service provider of the host.</param>
/// <param name="configuration">The <see cref="IConfiguration"/>.</param>
/// <param name="logger">The <see cref="ILogger{TCategoryName}"/>.</param>
public sealed class EventStoreMigration(
    IChronicleClient own,
    IEventStore target,
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<EventStoreMigration> logger) : BackgroundService
{
    /// <summary>
    /// The configuration key of the event store to copy the events of.
    /// </summary>
    public const string SourceKey = "Identity:Application:MigrateFromEventStore";

    /// <summary>
    /// The configuration key of how the event store to copy the events of names the properties of its events: camelCase, or
    /// anything else for Chronicle's default naming, which is what a store created before the naming was set holds.
    /// </summary>
    public const string SourceNamingKey = "Identity:Application:MigrateFromNamingPolicy";

    const int PageAttempts = 30;

    /// <summary>
    /// Makes the event to import from an event of the old store.
    /// </summary>
    /// <param name="source">The name of the old event store.</param>
    /// <param name="appended">The event as the old store holds it.</param>
    /// <returns>The event to import.</returns>
    public static EventForEventSourceId Entry(string source, AppendedEvent appended)
    {
        var context = appended.Context;
        return new(context.EventSourceId, appended.Content)
        {
            Subject = context.Subject,
            IdempotencyKey = new IdempotencyKey($"migrated-from:{source}:{context.SequenceNumber.Value}"),
            EventStreamType = context.EventStreamType,
            EventStreamId = context.EventStreamId,
            EventSourceType = context.EventSourceType,
            Occurred = context.Occurred,
            CorrelationId = context.CorrelationId,
            CausedBy = context.CausedBy,
            Generation = context.AppendedGeneration,
            SourceSequenceNumber = context.SequenceNumber,
            Tags = context.Tags.Select(tag => tag.Value)
        };
    }

    /// <summary>
    /// Chooses the naming policy to read the old store with.
    /// </summary>
    /// <param name="configured">The configured naming of the old store, if any.</param>
    /// <returns>The <see cref="INamingPolicy"/> that names the properties the way the old store does.</returns>
    public static INamingPolicy SourceNaming(string? configured) =>
        string.Equals(configured, "camelCase", StringComparison.OrdinalIgnoreCase) ? new CamelCaseNamingPolicy() : new DefaultNamingPolicy();

    /// <summary>
    /// Gets whether a store is empty, which is the only store the events are imported into.
    /// </summary>
    /// <param name="next">The sequence number the next event of the store gets.</param>
    /// <returns>True when nothing has been appended.</returns>
    public static bool IsEmpty(EventSequenceNumber next) => next == EventSequenceNumber.First;

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var source = configuration[SourceKey];
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        for (var attempt = 1; attempt <= PageAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await Migrate(source, stoppingToken);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.MigrationFailed(exception, source, attempt);
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }

    async Task Migrate(string source, CancellationToken cancellationToken)
    {
        if (!IsEmpty(await target.EventLog.GetNextSequenceNumber()))
        {
            logger.AlreadyMigrated(target.Name.Value, source);
            return;
        }

        var events = new List<EventForEventSourceId>();
        var from = EventSequenceNumber.First;
        using var oldClient = Old();
        var old = await oldClient.GetEventStore(source, target.Namespace, RegistrationMode.EventTypesOnly);
        while (true)
        {
            var page = await old.EventLog.GetFromSequenceNumber(from);
            if (page.Count == 0)
            {
                break;
            }

            events.AddRange(page.Select(appended => Entry(source, appended)));
            from = page[^1].Context.SequenceNumber.Next();
        }

        logger.Migrating(events.Count, source, target.Name.Value);
        var result = await target.EventLog.Import(events, new ImportOptions(), cancellationToken: cancellationToken);
        logger.Migrated(events.Count, source, target.Name.Value, result.ToString() ?? string.Empty);
    }

    ChronicleClient Old() => new(
        own.Options,
        services.GetService(typeof(IClientArtifactsProvider)) as IClientArtifactsProvider ?? DefaultClientArtifactsProvider.Default,
        services,
        services.GetService(typeof(IIdentityProvider)) as IIdentityProvider,
        services.GetService(typeof(ICorrelationIdAccessor)) as ICorrelationIdAccessor,
        services.GetService(typeof(IEventStoreNamespaceResolver)) as IEventStoreNamespaceResolver,
        services.GetService(typeof(ILoggerFactory)) as ILoggerFactory,
        SourceNaming(configuration[SourceNamingKey]));
}

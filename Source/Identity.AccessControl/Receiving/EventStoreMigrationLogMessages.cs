// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// Log messages of <see cref="EventStoreMigration"/>.
/// </summary>
internal static partial class EventStoreMigrationLogMessages
{
    [LoggerMessage(LogLevel.Information, "Event store '{Target}' holds events already, so nothing is copied into it from '{Source}'")]
    internal static partial void AlreadyMigrated(this ILogger<EventStoreMigration> logger, string target, string source);

    [LoggerMessage(LogLevel.Information, "Copying {Count} events from event store '{Source}' into '{Target}'")]
    internal static partial void Migrating(this ILogger<EventStoreMigration> logger, int count, string source, string target);

    [LoggerMessage(LogLevel.Information, "Copied {Count} events from event store '{Source}' into '{Target}': {Result}")]
    internal static partial void Migrated(this ILogger<EventStoreMigration> logger, int count, string source, string target, string result);

    [LoggerMessage(LogLevel.Warning, "Copying the events of event store '{Source}' failed (attempt {Attempt}); trying again")]
    internal static partial void MigrationFailed(this ILogger<EventStoreMigration> logger, Exception exception, string source, int attempt);
}

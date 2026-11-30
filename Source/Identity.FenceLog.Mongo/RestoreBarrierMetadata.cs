// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using MongoDB.Bson;

namespace Cratis.Identity.Revocation.Operational;

/// <summary>Interprets the restore barrier persisted in independent custody.</summary>
internal static class RestoreBarrierMetadata
{
    /// <summary>Requires the current owner's replay checkpoint and any required Chronicle publication.</summary>
    /// <param name="metadata">The independent custody metadata.</param>
    /// <param name="sequence">The sequence of the restore barrier.</param>
    /// <param name="owner">The current recovery lease holder.</param>
    /// <exception cref="RevocationPending">The barrier is absent or the owner has not confirmed the required progress.</exception>
    internal static void RequireReplayProgress(BsonDocument metadata, long sequence, string owner)
    {
        var pending = ReadPendingRestore(metadata) ?? throw new RevocationPending();
        var chronicleRestored = pending.Kind is RestoreKind.Chronicle or RestoreKind.Both;
        var applied = metadata.GetValue("appliedThrough", 0L).AsInt64;
        var published = metadata.GetValue("publishedThrough", 0L).AsInt64;
        var nonce = metadata.GetValue("nonce", string.Empty).AsString;
        if (nonce != owner || applied < sequence)
        {
            throw new RevocationPending();
        }

        if (chronicleRestored && published < sequence)
        {
            throw new RevocationPending();
        }
    }

    /// <summary>Matches custody with the expected continuity and no live recovery lease.</summary>
    /// <param name="instanceId">The expected custody identity.</param>
    /// <param name="minimumSequence">The independently recorded continuity floor.</param>
    /// <param name="now">The time used to check the lease expiry.</param>
    /// <returns>The filter for offline preparation.</returns>
    internal static BsonDocument Quiesced(string instanceId, long minimumSequence, DateTimeOffset now) => new()
    {
        { "_id", "metadata" },
        { "instanceId", instanceId },
        { "allocated", new BsonDocument("$gte", minimumSequence) },
        { "$or", new BsonArray { new BsonDocument("owner", new BsonDocument("$exists", false)), new BsonDocument("leaseUntil", new BsonDocument("$lte", now.UtcDateTime)) } }
    };

    /// <summary>Restricts a custody filter to the pending restore identity.</summary>
    /// <param name="filter">The custody filter to extend.</param>
    /// <param name="id">The expected restore identity.</param>
    /// <returns>The updated filter.</returns>
    internal static BsonDocument Pending(BsonDocument filter, string id) => filter.Add("pendingRestore.id", id);

    /// <summary>Identifies a prepared, incomplete restore declaration.</summary>
    /// <param name="id">The restore identity.</param>
    /// <param name="epoch">The epoch allocated to the restore.</param>
    /// <returns>The declaration's identifying fields and status.</returns>
    internal static BsonDocument Declaration(string id, long epoch) => new()
    {
        { "_id", $"restore:{id}" }, { "epoch", epoch }, { "prepared", true }, { "completed", false }
    };

    /// <summary>Reads the active restore barrier from custody.</summary>
    /// <param name="metadata">The independent custody metadata.</param>
    /// <returns>The pending restore, or null if there is no barrier.</returns>
    /// <exception cref="RevocationPending">The pending restore declaration is invalid.</exception>
    internal static PendingRestore? ReadPendingRestore(BsonDocument metadata)
    {
        if (!metadata.TryGetValue("pendingRestore", out var value))
        {
            return null;
        }

        var id = value["id"].AsString;
        var kind = (RestoreKind)value["kind"].AsInt32;
        var detected = value["detected"].AsBoolean;
        RequireDeclaration(id, kind);
        if (detected && kind != RestoreKind.Operational)
        {
            throw new RevocationPending();
        }

        return new(id, kind, detected);
    }

    /// <summary>Validates the restore identity and kind.</summary>
    /// <param name="restoreId">The restore identity.</param>
    /// <param name="kind">The consumers requiring replay.</param>
    /// <exception cref="RevocationPending">The identity is missing or the kind does not declare a restore.</exception>
    internal static void RequireDeclaration(string restoreId, RestoreKind kind)
    {
        if (string.IsNullOrWhiteSpace(restoreId) || !IsRestoreKind(kind))
        {
            throw new RevocationPending();
        }
    }

    /// <summary>Advances a nonnegative sequence or epoch.</summary>
    /// <param name="value">The current sequence or epoch.</param>
    /// <returns>The next value.</returns>
    /// <exception cref="RevocationPending">The current value is negative.</exception>
    /// <exception cref="OverflowException">The next value is not representable.</exception>
    internal static long Next(long value) => value < 0 ? throw new RevocationPending() : checked(value + 1);

    /// <summary>Confirms that a retried declaration is the same incomplete restore.</summary>
    /// <param name="pending">The requested restore.</param>
    /// <param name="current">The active restore barrier, if present.</param>
    /// <param name="existing">The persisted declaration for the requested identity, if present.</param>
    /// <param name="epoch">The current custody epoch.</param>
    /// <returns>The already allocated recovery epoch.</returns>
    /// <exception cref="FenceLogConflict">The request does not match the active incomplete restore.</exception>
    internal static long RetryBarrier(PendingRestore pending, PendingRestore? current, BsonDocument? existing, long epoch)
    {
        if (existing is null || current != pending || !existing.GetValue("prepared", false).AsBoolean)
        {
            throw new FenceLogConflict();
        }

        if (existing.GetValue("completed", false).AsBoolean || existing["epoch"].AsInt64 != epoch)
        {
            throw new FenceLogConflict();
        }

        return epoch;
    }

    static bool IsRestoreKind(RestoreKind kind) => kind != RestoreKind.None && Enum.IsDefined(kind);
}

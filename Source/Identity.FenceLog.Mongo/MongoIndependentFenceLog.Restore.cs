// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using static Cratis.Identity.Revocation.Operational.RestoreBarrierMetadata;

namespace Cratis.Identity.Revocation.Operational;

public sealed partial class MongoIndependentFenceLog
{
    /// <summary>Prepares a restore in independent custody before either consumer is restored.</summary>
    /// <remarks>All Identity hosts must be stopped before calling this operation.</remarks>
    /// <param name="instanceId">The independently recorded custody identity.</param>
    /// <param name="minimumSequence">The independently recorded continuity floor.</param>
    /// <param name="restore">The restore identity and consumers; retry with the same declaration if the outcome is unknown.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <returns>The pending recovery epoch.</returns>
    /// <exception cref="RevocationPending">The restore is a detected rollback or the custody identity or continuity floor is invalid.</exception>
    public Task<long> PrepareRestore(string instanceId, long minimumSequence, PendingRestore restore, CancellationToken cancellationToken)
    {
        RequireDeclaration(restore.Id, restore.Kind);
        if (restore.Detected || string.IsNullOrWhiteSpace(instanceId) || minimumSequence < 0)
        {
            throw new RevocationPending();
        }

        return InTransaction((transaction, token) => RecordBarrier(transaction, Quiesced(instanceId, minimumSequence, UtcNow), restore, token), cancellationToken);
    }

    /// <inheritdoc/>
    public Task<long> RegisterDetectedRollback(string restoreId, string owner, CancellationToken cancellationToken)
    {
        RequireDeclaration(restoreId, RestoreKind.Operational);
        return InTransaction((transaction, token) => RecordBarrier(transaction, Owned(owner), new(restoreId, RestoreKind.Operational, Detected: true), token), cancellationToken);
    }

    /// <inheritdoc/>
    public Task<long> RegisterRestore(string restoreId, RestoreKind kind, string owner, CancellationToken cancellationToken)
    {
        RequireDeclaration(restoreId, kind);
        return InTransaction(
            async (transaction, token) =>
            {
                var metadata = await _metadata.Find(transaction, Pending(Owned(owner), restoreId)).FirstOrDefaultAsync(token) ?? throw new RevocationPending();
                if (ReadPendingRestore(metadata)?.Kind != kind)
                {
                    throw new FenceLogConflict();
                }

                var epoch = metadata["epoch"].AsInt64;
                var result = await _metadata.UpdateOneAsync(transaction, Declaration(restoreId, epoch), new BsonDocument("$set", new BsonDocument("owner", owner)), cancellationToken: token);
                RequireMatched(result);
                return epoch;
            },
            cancellationToken);
    }

    /// <inheritdoc/>
    public Task CompleteRestore(string owner, string restoreId, bool restrictionsReestablished, CancellationToken cancellationToken) =>
        InTransaction(
            async (transaction, token) =>
            {
                var filter = Pending(Owned(owner), restoreId);
                var metadata = await _metadata.Find(transaction, filter).FirstOrDefaultAsync(token) ?? throw new RevocationPending();
                var epoch = metadata["epoch"].AsInt64;
                var declarationFilter = Declaration(restoreId, epoch).Add("owner", owner);
                var declaration = await _metadata.Find(transaction, declarationFilter).FirstOrDefaultAsync(token) ?? throw new RevocationPending();
                RequireReplayProgress(metadata, declaration["sequence"].AsInt64, owner);

                var result = await _metadata.UpdateOneAsync(
                    transaction,
                    declarationFilter,
                    new BsonDocument("$set", new BsonDocument("completed", true)),
                    cancellationToken: token);
                RequireMatched(result);
                result = await _metadata.UpdateOneAsync(
                    transaction,
                    Pending(Owned(owner), restoreId).Add("epoch", epoch),
                    new BsonDocument
                    {
                        { "$set", new BsonDocument("clearedEpoch", restrictionsReestablished ? epoch : -1L) },
                        { "$unset", new BsonDocument("pendingRestore", string.Empty) }
                    },
                    cancellationToken: token);
                RequireMatched(result);
                return true;
            },
            cancellationToken);

    async Task<long> RecordBarrier(IClientSessionHandle transaction, BsonDocument filter, PendingRestore pending, CancellationToken token)
    {
        var metadata = await _metadata.Find(transaction, filter).FirstOrDefaultAsync(token) ?? throw new RevocationPending();
        var epoch = metadata["epoch"].AsInt64;
        var current = ReadPendingRestore(metadata);
        var existing = await _metadata.Find(transaction, new BsonDocument("_id", $"restore:{pending.Id}")).FirstOrDefaultAsync(token);
        if (current is not null || existing is not null)
        {
            return RetryBarrier(pending, current, existing, epoch);
        }

        return await AppendBarrier(transaction, filter, pending, (Next(epoch), Next(metadata["allocated"].AsInt64)), token);
    }

    async Task<long> AppendBarrier(IClientSessionHandle transaction, BsonDocument filter, PendingRestore pending, (long Epoch, long Sequence) position, CancellationToken token)
    {
        var (epoch, sequence) = position;
        var result = await _metadata.UpdateOneAsync(
            transaction,
            filter.Add("pendingRestore", new BsonDocument("$exists", false)),
            new BsonDocument("$set", new BsonDocument
            {
                { "epoch", epoch }, { "allocated", sequence },
                { "pendingRestore", new BsonDocument { { "id", pending.Id }, { "kind", (int)pending.Kind }, { "detected", pending.Detected } } }
            }),
            cancellationToken: token);
        RequireMatched(result);
        var intent = new RecoveryEpochIntent(pending.Id, epoch, UtcNow, Guid.NewGuid(), sequence);
        await _metadata.InsertOneAsync(transaction, Declaration(pending.Id, epoch).Add("kind", (int)pending.Kind).Add("sequence", sequence), cancellationToken: token);
        await _entries.InsertOneAsync(
            transaction,
            new BsonDocument
            {
                { "_id", intent.FenceId.ToString("D") }, { "sequence", sequence }, { "state", (int)ReservationState.Epoch },
                { "payload", JsonSerializer.Serialize(intent) }
            },
            cancellationToken: token);
        return epoch;
    }
}

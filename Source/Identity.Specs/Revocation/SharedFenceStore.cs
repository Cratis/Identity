// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;

namespace Cratis.Identity.RevocationSpecs;

/// <summary>Shared atomic authority for protocol specs; gates surround, never replace, the atomic boundary.</summary>
internal sealed class SharedFenceStore : IFenceStore
{
    readonly object _gate = new();
    readonly Dictionary<string, GrantState> _states = [];
    long _sequence;

    internal Func<Task>? BeforeRedeem { get; set; }
    internal Func<Task>? BeforeRevoke { get; set; }
    internal bool FailDeliveryMark { get; set; }
    internal bool FailConfirmation { get; set; }
    internal FaultPoints Faults { get; } = new();

    internal sealed record Snapshotted(Dictionary<string, GrantState> States, long Sequence);

    internal Snapshotted Snapshot()
    {
        lock (_gate)
        {
            return new(new(_states), _sequence);
        }
    }

    internal void Restore(Snapshotted snapshot)
    {
        lock (_gate)
        {
            _states.Clear();
            foreach (var (grantId, state) in snapshot.States)
            {
                _states[grantId] = state;
            }

            _sequence = snapshot.Sequence;
        }
    }

    public Task<GrantState?> Read(string grantId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(_states.GetValueOrDefault(grantId));
        }
    }

    public async Task<GrantFence> Commit(string grantId, string subject, RevocationReason reason, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var state = await Read(grantId, cancellationToken);
            if (state?.Fence is { } existing)
            {
                return existing;
            }

            if (BeforeRevoke is not null)
            {
                await BeforeRevoke();
            }

            lock (_gate)
            {
                if (_states.GetValueOrDefault(grantId)?.Version != state?.Version)
                {
                    continue;
                }

                var fence = state is { ReusePending: true }
                    ? new GrantFence(Guid.NewGuid(), ++_sequence, grantId, state.Outbox[0].Subject, RevocationReason.RefreshTokenReused, DateTimeOffset.UnixEpoch)
                    : new GrantFence(Guid.NewGuid(), ++_sequence, grantId, subject, reason, DateTimeOffset.UnixEpoch);
                _states[grantId] = new(grantId, (state?.Version ?? 0) + 1, null, fence, [.. state?.Outbox ?? [], .. FenceRecordFactory.Entries(fence)]);
                Faults.Reach(FaultPoint.AfterCommit);
                return fence;
            }
        }

        throw new RevocationPending();
    }

    public Task MarkReusePending(string grantId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var state = _states[grantId];
            if (state is { Fence: null, ReusePending: false })
            {
                _states[grantId] = state with { Version = state.Version + 1, ReusePending = true };
            }

            return Task.CompletedTask;
        }
    }

    public Task<GrantState> RecordFamilyStart(string grantId, string tokenId, string subject, DateTimeOffset startedAt, DateTimeOffset absoluteExpiresAt, CancellationToken cancellationToken) =>
        RecordFamilyStart(new FamilyStart(grantId, tokenId, subject, startedAt, absoluteExpiresAt), cancellationToken);

    public Task<GrantState> RecordFamilyStart(FamilyStart start, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_states.TryGetValue(start.GrantId, out var state))
            {
                return Task.FromResult(state);
            }

            state = new(start.GrantId, 1, start.TokenId, null, [OutboxEntry.Create(FactKind.FamilyStarted, start.GrantId, start.Subject, start.StartedAt, start.AbsoluteExpiresAt)], 0, start.Link)
            {
                IdleExpiresAt = RefreshFamilyDeadline.From(start.StartedAt, start.AbsoluteExpiresAt)
            };
            _states[start.GrantId] = state;
            return Task.FromResult(state);
        }
    }

    public async Task<RedeemOutcome> RedeemAndInstall(string grantId, string consumedId, string successorId, long expectedVersion, CancellationToken cancellationToken, DateTimeOffset? rotationAt = null)
    {
        if (BeforeRedeem is not null)
        {
            await BeforeRedeem();
        }

        lock (_gate)
        {
            if (!_states.TryGetValue(grantId, out var state))
            {
                return RedeemOutcome.Unknown;
            }

            if (state is { Fence: not null } or { ReusePending: true })
            {
                return RedeemOutcome.Fenced;
            }

            if (state.CurrentRefreshTokenId != consumedId)
            {
                return RedeemOutcome.NotCurrent;
            }

            if (state.Version != expectedVersion)
            {
                return RedeemOutcome.VersionConflict;
            }

            if (rotationAt is { } now && RefreshFamilyDeadline.Effective(state) <= now) return RedeemOutcome.Expired;
            _states[grantId] = state with
            {
                Version = state.Version + 1,
                CurrentRefreshTokenId = successorId,
                IdleExpiresAt = Advance(state, rotationAt)
            };
            return RedeemOutcome.Installed;
        }
    }

    static DateTimeOffset? Advance(GrantState state, DateTimeOffset? rotationAt) =>
        rotationAt is { } at ? RefreshFamilyDeadline.Advance(state, at) : state.IdleExpiresAt;

    public Task<IReadOnlyList<GrantState>> Undelivered(int limit, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<GrantState>>(_states.Values.Where(state => state.ReusePending || state.Outbox.Any(entry => entry.State != OutboxState.Delivered)).Take(limit).ToArray());
        }
    }

    public Task ConfirmLog(GrantFence fence, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (FailConfirmation)
            {
                throw new RevocationPending();
            }

            var state = _states[fence.GrantId];
            if (state.Fence != fence)
            {
                throw new FenceLogConflict();
            }

            _states[fence.GrantId] = state with { Version = state.Version + 1, Outbox = state.Outbox.Select(entry => entry.State == OutboxState.Pending ? entry with { State = OutboxState.LogConfirmed } : entry).ToArray() };
            Faults.Reach(FaultPoint.AfterConfirm);
            return Task.CompletedTask;
        }
    }

    public Task Delivered(string grantId, string outboxId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (FailDeliveryMark)
            {
                throw new RevocationPending();
            }

            var state = _states[grantId];
            _states[grantId] = state with { Version = state.Version + 1, Outbox = state.Outbox.Select(entry => entry.Id == outboxId ? entry with { State = OutboxState.Delivered } : entry).ToArray() };
            Faults.Reach(FaultPoint.AfterDelivery);
            return Task.CompletedTask;
        }
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;

namespace Cratis.Identity.RevocationSpecs.given;

public class a_recovery_pass : Specification
{
    private protected IRecoveryLog _log;
    private protected IRecoveryStore _operational;
    private protected IReservationAuthority _authority;
    private protected IRecoveryFactWriter _facts;
    private protected IRevocationFactWriter _restrictionFacts;
    private protected DispatchRevocationOutbox _dispatch;
    private protected IFenceStore _fences;
    private protected RecoveryGate _gate;
    private protected RecoverySession _session;
    private protected FenceLogOptions _options;
    private protected ReconcileRecovery _recovery;
    private protected RecoveryCustody _custody;
    private protected RecoveryCheckpoint? _checkpoint;
    private protected FenceRecord _record;
    protected bool _contains;
    protected long _allocated;
    protected long _watermark;
    private protected List<RecoveryEpochIntent> _epochs;
    private protected List<(FenceRecord Record, bool Reset)> _applied;
    protected Exception? _failure;

    void Establish()
    {
        _log = Substitute.For<IRecoveryLog>();
        _operational = Substitute.For<IRecoveryStore>();
        _authority = Substitute.For<IReservationAuthority>();
        _facts = Substitute.For<IRecoveryFactWriter>();
        _fences = Substitute.For<IFenceStore>();
        _gate = new();
        _session = new() { Bound = true };
        _options = new() { InstanceId = "test-custody" };
        _custody = new("test-custody", 1, "original", 0, 0);
        _checkpoint = new("test-custody", 1, "original");
        var fence = new GrantFence(Guid.NewGuid(), 1, "grant", Guid.NewGuid().ToString("D"), RevocationReason.RefreshTokenReused, DateTimeOffset.UnixEpoch);
        var entries = FenceRecordFactory.Entries(fence);
        _record = new(fence, entries.Select(entry => entry.Id).ToArray(), entries);
        _contains = true;
        _allocated = _watermark = 1;
        _epochs = [];
        _applied = [];
        _log.Custody(Arg.Any<CancellationToken>()).Returns(_ => _custody);
        _log.Acquire(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        _log.Read(0, Arg.Any<CancellationToken>()).Returns(_ => [_record]);
        _log.Watermark(Arg.Any<CancellationToken>()).Returns(_ => _watermark);
        _log.AllocatedThrough(Arg.Any<CancellationToken>()).Returns(_ => _allocated);
        _log.Checkpoint(Arg.Any<string>(), Arg.Any<RecoveryCheckpoint>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var checkpoint = call.Arg<RecoveryCheckpoint>();
            _custody = _custody with { AppliedThrough = checkpoint.AppliedThrough, Nonce = checkpoint.Nonce };
            return Task.CompletedTask;
        });
        _log.RegisterRestore(Arg.Any<string>(), Arg.Any<RestoreKind>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
            _custody.PendingRestore is { } pending && pending.Id == call.ArgAt<string>(0) && pending.Kind == call.Arg<RestoreKind>()
                ? _custody.Epoch : throw new RevocationPending());
        _log.EpochIntents(Arg.Any<CancellationToken>()).Returns(_ => _epochs);
        _log.CompleteRestore(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            _custody = _custody with { ClearedEpoch = call.Arg<bool>() ? _custody.Epoch : -1, PendingRestore = null };
            return Task.CompletedTask;
        });
        _operational.Checkpoint(Arg.Any<CancellationToken>()).Returns(_ => _checkpoint);
        _operational.Contains(Arg.Any<FenceRecord>(), Arg.Any<CancellationToken>()).Returns(_ => _contains);
        _operational.Apply(Arg.Any<FenceRecord>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            _applied.Add((call.Arg<FenceRecord>(), call.Arg<bool>()));
            _contains = true;
            return Task.CompletedTask;
        });
        _operational.Save(Arg.Any<RecoveryCheckpoint?>(), Arg.Any<RecoveryCheckpoint>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            if (_checkpoint != call.ArgAt<RecoveryCheckpoint?>(0))
            {
                throw new RevocationPending();
            }

            _checkpoint = call.ArgAt<RecoveryCheckpoint>(1);
            return Task.CompletedTask;
        });
        _fences.Undelivered(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(_ => []);
        _restrictionFacts = Substitute.For<IRevocationFactWriter>();
        _dispatch = new(_fences, new ConfirmFenceLog(_fences, Substitute.For<IFenceLog>()), _restrictionFacts);
        _recovery = Replica(_gate, _session, _options);
    }

    private protected ReconcileRecovery Replica(RecoveryGate gate, RecoverySession session, FenceLogOptions options)
    {
        var log = new RecoveryLogAdapter(_log, PrepareDetectedRollback);
        return new(log, _operational, _authority, new ReconcileReservation(log, _authority), _facts, _dispatch, gate, session, options, TimeProvider.System);
    }

    private protected void Prepare(PendingRestore restore)
    {
        _custody = _custody with { Epoch = _custody.Epoch + 1, PendingRestore = restore };
        _watermark = ++_allocated;
        _epochs.Add(new(restore.Id, _custody.Epoch, DateTimeOffset.UnixEpoch, Guid.NewGuid(), _allocated));
    }

    protected async Task Run() => _failure = await Catch.Exception(() => _recovery.Run(CancellationToken.None));

    long PrepareDetectedRollback(string restoreId)
    {
        Prepare(new PendingRestore(restoreId, RestoreKind.Operational, Detected: true));
        return _custody.Epoch;
    }

    /// <summary>Handles the default interface method without routing it through NSubstitute.</summary>
    /// <param name="inner">The substitute for the remaining recovery log operations.</param>
    /// <param name="prepareDetectedRollback">The fixture callback that records a detected rollback.</param>
    sealed class RecoveryLogAdapter(IRecoveryLog inner, Func<string, long> prepareDetectedRollback) : IRecoveryLog
    {
        public Task<long> RegisterDetectedRollback(string restoreId, string owner, CancellationToken cancellationToken) =>
            Task.FromResult(prepareDetectedRollback(restoreId));

        public Task<long> AllocatedThrough(CancellationToken cancellationToken) => inner.AllocatedThrough(cancellationToken);

        public Task<RecoveryCustody> Custody(CancellationToken cancellationToken) => inner.Custody(cancellationToken);

        public Task<bool> Acquire(string owner, CancellationToken cancellationToken) => inner.Acquire(owner, cancellationToken);

        public Task Checkpoint(string owner, RecoveryCheckpoint checkpoint, CancellationToken cancellationToken) => inner.Checkpoint(owner, checkpoint, cancellationToken);

        public Task CompleteRestore(string owner, string restoreId, bool restrictionsReestablished, CancellationToken cancellationToken) =>
            inner.CompleteRestore(owner, restoreId, restrictionsReestablished, cancellationToken);

        public Task<IReadOnlyList<FenceReservation>> Voided(CancellationToken cancellationToken) => inner.Voided(cancellationToken);

        public Task<IReadOnlyList<RecoveryEpochIntent>> EpochIntents(CancellationToken cancellationToken) => inner.EpochIntents(cancellationToken);

        public Task ConfirmPublication(string owner, long publishedThrough, CancellationToken cancellationToken) =>
            inner.ConfirmPublication(owner, publishedThrough, cancellationToken);

        public Task<long> RegisterRestore(string restoreId, RestoreKind kind, string owner, CancellationToken cancellationToken) =>
            inner.RegisterRestore(restoreId, kind, owner, cancellationToken);

        public Task<long> Reserve(Guid fenceId, string grantId, CancellationToken cancellationToken) => inner.Reserve(fenceId, grantId, cancellationToken);

        public Task<long> Append(FenceRecord record, CancellationToken cancellationToken) => inner.Append(record, cancellationToken);

        public Task<long> Watermark(CancellationToken cancellationToken) => inner.Watermark(cancellationToken);

        public Task<IReadOnlyList<FenceRecord>> Read(long after, CancellationToken cancellationToken) => inner.Read(after, cancellationToken);

        public Task<FenceRecord?> Tombstone(string grantId, CancellationToken cancellationToken) => inner.Tombstone(grantId, cancellationToken);

        public Task<long> RecoveryEpoch(CancellationToken cancellationToken) => inner.RecoveryEpoch(cancellationToken);

        public Task<long> AdvanceEpoch(string restoreId, CancellationToken cancellationToken) => inner.AdvanceEpoch(restoreId, cancellationToken);

        public Task<IReadOnlyList<FenceReservation>> Unresolved(CancellationToken cancellationToken) => inner.Unresolved(cancellationToken);

        public Task<ReservationState> Fence(FenceReservation reservation, CancellationToken cancellationToken) => inner.Fence(reservation, cancellationToken);

        public Task Resolve(FenceReservation reservation, FenceRecord? committed, CancellationToken cancellationToken) => inner.Resolve(reservation, committed, cancellationToken);
    }
}

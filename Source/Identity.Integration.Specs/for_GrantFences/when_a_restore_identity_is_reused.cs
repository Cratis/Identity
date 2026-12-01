// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;

namespace Cratis.Identity.Integration.for_GrantFences;

[Collection(IdentityCollection.Name)]
public class when_a_restore_identity_is_reused(IdentityHost host) : IAsyncLifetime
{
    Exception? _changedKind;
    Exception? _anotherHost;
    Exception? _wrongId;
    Exception? _beforeReplay;
    Exception? _completed;
    Exception? _pending;
    long _first;
    long _retry;
    long _admissionEpoch;

    public async ValueTask InitializeAsync()
    {
        const string id = "restore-test";
        const string owner = "host-one";
        var log = await FenceLogDatabase.Create(host);
        var instance = (await log.Custody(CancellationToken.None)).InstanceId;
        _first = await log.PrepareRestore(instance, 0, new(id, RestoreKind.Operational), CancellationToken.None);
        _retry = await log.PrepareRestore(instance, 0, new(id, RestoreKind.Operational), CancellationToken.None);
        _pending = await Catch.Exception(() => log.RecoveryEpoch(CancellationToken.None));
        await log.Acquire(owner, CancellationToken.None);
        _changedKind = await Catch.Exception(() => log.RegisterRestore(id, RestoreKind.Chronicle, owner, CancellationToken.None));
        await log.RegisterRestore(id, RestoreKind.Operational, owner, CancellationToken.None);
        _anotherHost = await Catch.Exception(() => log.CompleteRestore("host-two", id, false, CancellationToken.None));
        _wrongId = await Catch.Exception(() => log.CompleteRestore(owner, "wrong-id", false, CancellationToken.None));
        _beforeReplay = await Catch.Exception(() => log.CompleteRestore(owner, id, false, CancellationToken.None));
        await log.Checkpoint(owner, new RecoveryCheckpoint(instance, await log.AllocatedThrough(CancellationToken.None), owner), CancellationToken.None);
        await log.CompleteRestore(owner, id, false, CancellationToken.None);
        _completed = await Catch.Exception(() => log.RegisterRestore(id, RestoreKind.Operational, owner, CancellationToken.None));
        _admissionEpoch = await log.RecoveryEpoch(CancellationToken.None);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    [Fact] void should_allocate_the_epoch_only_once_for_the_live_retry() => _retry.ShouldEqual(_first);
    [Fact] void should_deny_request_admission_before_any_consumer_is_replayed() => _pending.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_refuse_a_changed_restore_kind() => _changedKind.ShouldBeOfExactType<FenceLogConflict>();
    [Fact] void should_refuse_completion_by_another_host() => _anotherHost.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_refuse_completion_with_a_different_restore_id() => _wrongId.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_refuse_completion_without_replay_progress() => _beforeReplay.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_refuse_a_completed_declaration() => _completed.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_expose_the_new_epoch_after_completion() => _admissionEpoch.ShouldEqual(_first);
}

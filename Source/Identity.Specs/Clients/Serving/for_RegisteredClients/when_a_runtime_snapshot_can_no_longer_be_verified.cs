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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.Extensions;

namespace Cratis.Identity.Clients.Serving.for_RegisteredClients;

[PerFactSpecificationLifecycle]
public class when_a_runtime_snapshot_can_no_longer_be_verified : Clients.given.client_commands
{
    static readonly TimeSpan _millisecond = TimeSpan.FromMilliseconds(1);
    readonly Clock _time = new();
    readonly IEventStore _eventStore = Substitute.For<IEventStore>();
    readonly EventType _redirectType = new("ClientRedirectUrisChanged", 1);
    readonly EventType _rotationType = new("ClientSecretRotated", 1);
    readonly IReadModels _readModels = Substitute.For<IReadModels>();
    ServiceProvider _services;
    RegisteredClients _first;
    RegisteredClients _second;
    ConfigurationApplicationStore _firstStore;
    ConfigurationApplicationStore _secondStore;
    string _configuredId;
    ClientRegistration _other;
    EventType? _pendingChange;
    ReducerState _progress = new(ObserverRunningState.Active, true, 9UL, 8UL, 8UL);
    Func<Task<IImmutableList<AppendedEvent>>> _readRetirements = () => Task.FromResult<IImmutableList<AppendedEvent>>(ImmutableList<AppendedEvent>.Empty);

    void Establish()
    {
        _configuredId = _descriptors.All().First().ClientId!;
        _other = _active with { Id = Guid.NewGuid(), ClientId = new("another-runtime-client") };
        _readModels.GetInstances<ClientRegistration>().Returns([_active, _other]);
        var retirementType = new EventType("ClientRetired", 1);
        _eventStore.EventTypes.GetEventTypeFor(typeof(ClientRetired)).Returns(retirementType);
        _eventStore.EventTypes.GetEventTypeFor(typeof(ClientRedirectUrisChanged)).Returns(_redirectType);
        _eventStore.EventTypes.GetEventTypeFor(typeof(ClientSecretRotated)).Returns(_rotationType);
        _eventStore.Reducers.GetStateFor<ClientRegistrationReducer>().Returns(_ => _progress);
        _eventStore.Reducers.GetFailedPartitionsFor<ClientRegistrationReducer>().Returns([]);
        _eventStore.EventLog.GetTailSequenceNumber(filterEventTypes: Arg.Any<IEnumerable<EventType>>()).Returns(call =>
            _pendingChange is { } change && call.Arg<IEnumerable<EventType>>().Contains(change)
                ? (EventSequenceNumber)9UL
                : EventSequenceNumber.Unavailable);
        _eventStore.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: Arg.Is<IEnumerable<EventType>>(types => types.SequenceEqual(new[] { retirementType })))
            .Returns(_ => _readRetirements());
        _services = new ServiceCollection().AddSingleton(_eventStore).AddSingleton(_readModels).BuildServiceProvider();
        _first = new(_services, _descriptors, NullLogger<RegisteredClients>.Instance, _time);
        _second = new(_services, _descriptors, NullLogger<RegisteredClients>.Instance, _time);
        var configured = Substitute.For<IProtocolCatalog>();
        configured.Applications.Returns([new ClientApplication(_descriptors.All().First())]);
        _firstStore = new(new ServedProtocolCatalog(configured, _first));
        _secondStore = new(new ServedProtocolCatalog(configured, _second));
    }

    [Fact]
    async Task should_expire_per_replica_and_restore_only_unretired_registrations()
    {
        var token = TestContext.Current.CancellationToken;
        var lifetime = RegisteredClientsRefresher.SnapshotLifetime;
        await _first.Refresh(token);
        _time.Advance(_millisecond);
        await _second.Refresh(token);
        _readRetirements = () => Task.FromException<IImmutableList<AppendedEvent>>(new InvalidOperationException());
        await Assert.ThrowsAsync<InvalidOperationException>(() => _first.Refresh(token));
        var pending = new TaskCompletionSource<IImmutableList<AppendedEvent>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _readRetirements = () => pending.Task;
        var overdue = _second.Refresh(token);

        _time.Advance(lifetime - (2 * _millisecond));
        (await Find(_firstStore, _active)).ShouldNotBeNull();
        _time.Advance(_millisecond);
        (await Find(_firstStore, _active)).ShouldBeNull();
        (await Find(_secondStore, _active)).ShouldNotBeNull();
        _time.Advance(_millisecond);
        pending.SetResult(ImmutableList<AppendedEvent>.Empty);
        await overdue;
        (await Find(_secondStore, _active)).ShouldBeNull();
        (await _firstStore.FindByClientIdAsync(_configuredId, token)).ShouldNotBeNull();
        (await _secondStore.FindByClientIdAsync(_configuredId, token)).ShouldNotBeNull();

        // The materialized view is still unchanged when the durable retirement becomes readable.
        var retirement = new AppendedEvent(EventContext.EmptyWithEventSourceId(_active.Id), new ClientRetired("policy", Now));
        _readRetirements = () => Task.FromResult<IImmutableList<AppendedEvent>>(ImmutableList.Create(retirement));
        foreach (var (snapshot, store) in new[] { (_first, _firstStore), (_second, _secondStore) })
        {
            await snapshot.Refresh(token);
            (await Find(store, _active)).ShouldBeNull();
            (await Find(store, _other)).ShouldNotBeNull();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_not_renew_while_a_committed_client_change_is_pending(bool rotatesSecret)
    {
        var token = TestContext.Current.CancellationToken;
        await _first.Refresh(token);
        (await Find(_firstStore, _active)).ShouldNotBeNull();

        _pendingChange = rotatesSecret ? _rotationType : _redirectType;
        _time.Advance(RegisteredClientsRefresher.SnapshotLifetime - _millisecond);
        await _first.Refresh(token);
        _time.Advance(_millisecond);
        (await Find(_firstStore, _active)).ShouldBeNull();
        (await _firstStore.FindByClientIdAsync(_configuredId, token)).ShouldNotBeNull();

        var updated = rotatesSecret
            ? _active with { SecretHash = _digester.Digest(Plaintext) }
            : _active with { Configuration = _configuration with { RedirectUris = ["https://client.example/new-callback"] } };
        _readModels.GetInstances<ClientRegistration>().Returns([updated, _other]);
        _progress = new(ObserverRunningState.Active, true, 10UL, 9UL, 9UL);
        await _first.Refresh(token);
        var restored = await Find(_firstStore, _active);
        restored.ShouldNotBeNull();
        restored.Registration.ShouldEqual(updated);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    async Task should_not_renew_if_reducer_verification_changes_during_the_row_read(bool partitionRecovers)
    {
        var token = TestContext.Current.CancellationToken;
        await _first.Refresh(token);
        (await Find(_firstStore, _active)).ShouldNotBeNull();

        // Another partition already advanced LastHandled past this rotation, but the row is still stale.
        _pendingChange = _rotationType;
        _progress = new(ObserverRunningState.Active, true, 11UL, 10UL, 10UL);
        IEnumerable<FailedPartition> failed = partitionRecovers
            ? [new(Guid.NewGuid(), nameof(ClientRegistrationReducer), _active.Id.ToString(), [])]
            : [];
        _eventStore.Reducers.GetFailedPartitionsFor<ClientRegistrationReducer>().Returns(_ => failed);
        _readModels.GetInstances<ClientRegistration>().Returns(_ =>
        {
            if (partitionRecovers)
            {
                // The row read returns its old value even though recovery is now observable.
                failed = [];
            }
            else
            {
                _progress = _progress with { RunningState = ObserverRunningState.Replaying };
            }

            return [_active, _other];
        });

        _time.Advance(RegisteredClientsRefresher.SnapshotLifetime - _millisecond);
        await _first.Refresh(token);
        _time.Advance(_millisecond);
        (await Find(_firstStore, _active)).ShouldBeNull();
        (await _firstStore.FindByClientIdAsync(_configuredId, token)).ShouldNotBeNull();

        failed = [];
        _progress = new(ObserverRunningState.Active, true, 11UL, 10UL, 10UL);
        var updated = _active with { SecretHash = _digester.Digest(Plaintext) };
        _readModels.Configure().GetInstances<ClientRegistration>().Returns([updated, _other]);
        await _first.Refresh(token);
        var restored = await Find(_firstStore, _active);
        restored.ShouldNotBeNull();
        restored.Registration.ShouldEqual(updated);
    }

    static ValueTask<ClientApplication?> Find(ConfigurationApplicationStore store, ClientRegistration registration) =>
        store.FindByClientIdAsync(registration.ClientId!.Value, TestContext.Current.CancellationToken);

    void Destroy() => _services.Dispose();

    sealed class Clock : TimeProvider
    {
        long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        internal void Advance(TimeSpan by) => _timestamp += by.Ticks;
    }
}

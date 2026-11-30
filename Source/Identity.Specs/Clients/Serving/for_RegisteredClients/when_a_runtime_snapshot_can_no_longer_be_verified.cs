// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Protocol.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Identity.Clients.Serving.for_RegisteredClients;

[PerFactSpecificationLifecycle]
public class when_a_runtime_snapshot_can_no_longer_be_verified : Clients.given.client_commands
{
    static readonly TimeSpan _millisecond = TimeSpan.FromMilliseconds(1);
    readonly Clock _time = new();
    readonly IEventStore _eventStore = Substitute.For<IEventStore>();
    readonly IReadModels _readModels = Substitute.For<IReadModels>();
    ServiceProvider _services;
    RegisteredClients _first;
    RegisteredClients _second;
    ConfigurationApplicationStore _firstStore;
    ConfigurationApplicationStore _secondStore;
    string _configuredId;
    ClientRegistration _other;
    Func<Task<IImmutableList<AppendedEvent>>> _readRetirements = () => Task.FromResult<IImmutableList<AppendedEvent>>(ImmutableList<AppendedEvent>.Empty);

    void Establish()
    {
        _configuredId = _descriptors.All().First().ClientId!;
        _other = _active with { Id = Guid.NewGuid(), ClientId = new("another-runtime-client") };
        _readModels.GetInstances<ClientRegistration>().Returns([_active, _other]);
        var retirementType = new EventType("ClientRetired", 1);
        _eventStore.EventTypes.GetEventTypeFor(typeof(ClientRetired)).Returns(retirementType);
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

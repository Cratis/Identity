// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Observation;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Reducers;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Resources.Serving;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Identity.Clients.Serving.for_RegisteredClients;

[PerFactSpecificationLifecycle]
public class when_a_runtime_snapshot_can_no_longer_be_verified : given.client_commands
{
    const string PreviousPlaintext = "synthetic-previous-secret";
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
    EventSequenceNumber _committed = 8UL;
    Func<Task<IImmutableList<AppendedEvent>>> _readRetirements = () => Task.FromResult<IImmutableList<AppendedEvent>>(ImmutableList<AppendedEvent>.Empty);

    void Establish()
    {
        _configuredId = _descriptors.All().First().ClientId;
        _active = _active with { LastAppliedSequenceNumber = _committed.Value };
        _other = _active with { Id = Guid.NewGuid(), ClientId = new("another-runtime-client"), LastAppliedSequenceNumber = 10UL };
        _readModels.GetInstances<ClientRegistration>().Returns([_active, _other]);
        var registrationType = RegisterEventType<ClientRegistered>();
        var redirectType = RegisterEventType<ClientRedirectUrisChanged>();
        var rotationType = RegisterEventType<ClientSecretRotated>();
        var retirementType = RegisterEventType<ClientRetired>();
        EventType[] relevantTypes = [registrationType, redirectType, rotationType, retirementType];
        _eventStore.EventLog.GetTailSequenceNumber(_active.Id, filterEventTypes: Arg.Is<IEnumerable<EventType>>(types => relevantTypes.All(types.Contains)))
            .Returns(_ => _committed);
        _eventStore.EventLog.GetTailSequenceNumber(_other.Id, filterEventTypes: Arg.Any<IEnumerable<EventType>>()).Returns((EventSequenceNumber)10UL);
        _eventStore.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: Arg.Is<IEnumerable<EventType>>(types => types.SequenceEqual(new[] { retirementType })))
            .Returns(_ => _readRetirements());
        _services = new ServiceCollection().AddSingleton(_eventStore).AddSingleton(_readModels).BuildServiceProvider();
        _first = new(_services, _descriptors, NullLogger<RegisteredClients>.Instance, _time);
        _second = new(_services, _descriptors, NullLogger<RegisteredClients>.Instance, _time);
        var configured = Substitute.For<IProtocolCatalog>();
        configured.Applications.Returns([new ClientApplication(_descriptors.All().First())]);
        var registeredScopes = Substitute.For<IRegisteredScopes>();
        registeredScopes.Scopes.Returns([]);
        _firstStore = new(new ServedProtocolCatalog(configured, _first, registeredScopes));
        _secondStore = new(new ServedProtocolCatalog(configured, _second, registeredScopes));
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
    async Task should_expire_while_a_committed_client_change_has_not_caught_up(bool rotatesSecret)
    {
        // The observer stays Active with no recorded failures while this partition catches up.
        // The other partition already advanced observer-wide progress past the pending change.
        _eventStore.Reducers.GetStateFor<ClientRegistrationReducer>().Returns(new ReducerState(ObserverRunningState.Active, true, 11UL, 10UL, 10UL));
        _eventStore.Reducers.GetFailedPartitionsFor<ClientRegistrationReducer>().Returns([]);
        _eventStore.EventLog.GetTailSequenceNumber(filterEventTypes: Arg.Any<IEnumerable<EventType>>()).Returns((EventSequenceNumber)10UL);

        var token = TestContext.Current.CancellationToken;
        await _first.Refresh(token);
        _time.Advance(RegisteredClientsRefresher.SnapshotLifetime - _millisecond);
        await _first.Refresh(token);
        _time.Advance(_millisecond);
        (await Accepts(PreviousPlaintext)).ShouldBeTrue();

        _committed = 9UL;
        await _first.Refresh(token);
        (await Find(_firstStore, _active)).ShouldBeNull();
        (await Accepts(PreviousPlaintext)).ShouldBeFalse();
        (await _firstStore.FindByClientIdAsync(_configuredId, token)).ShouldNotBeNull();

        var reducer = new ClientRegistrationReducer();
        var context = EventContext.EmptyWithEventSourceId(_active.Id) with { SequenceNumber = _committed };
        string[] redirects = ["https://client.example/new-callback"];
        var updated = rotatesSecret
            ? reducer.On(new ClientSecretRotated(ClientSecretId.New(), _digester.Digest(Plaintext), Now, Now), _active, context)
            : reducer.On(new ClientRedirectUrisChanged(redirects), _active, context);
        _readModels.GetInstances<ClientRegistration>().Returns([updated, _other]);
        await _first.Refresh(token);
        var restored = await Find(_firstStore, _active);
        restored.ShouldNotBeNull();
        if (rotatesSecret)
        {
            (await Accepts(Plaintext)).ShouldBeTrue();
            (await Accepts(PreviousPlaintext)).ShouldBeFalse();
        }
        else
        {
            restored.Registration.Configuration.RedirectUris.ShouldEqual(redirects);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    async Task should_not_serve_without_an_actual_matching_sequence(bool missingRowSequence)
    {
        ulong? rowSequence = missingRowSequence ? null : EventSequenceNumber.Unavailable.Value;
        _committed = missingRowSequence ? EventSequenceNumber.First : EventSequenceNumber.Unavailable;
        _readModels.GetInstances<ClientRegistration>().Returns([_active with { LastAppliedSequenceNumber = rowSequence }, _other]);
        await _first.Refresh(TestContext.Current.CancellationToken);
        (await Find(_firstStore, _active)).ShouldBeNull();
    }

    async Task<bool> Accepts(string secret) =>
        (await Find(_firstStore, _active))?.Registration is { } registration && RegisteredClientSecrets.IsValid(registration, secret, _digester, Now);

    EventType RegisterEventType<T>()
    {
        var type = new EventType(typeof(T).Name, 1);
        _eventStore.EventTypes.GetEventTypeFor(typeof(T)).Returns(type);
        return type;
    }

    static ValueTask<ClientApplication?> Find(ConfigurationApplicationStore store, ClientRegistration registration) =>
        store.FindByClientIdAsync(registration.ClientId.Value, TestContext.Current.CancellationToken);

    void Destroy() => _services.Dispose();

    sealed class Clock : TimeProvider
    {
        long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        internal void Advance(TimeSpan by) => _timestamp += by.Ticks;
    }
}

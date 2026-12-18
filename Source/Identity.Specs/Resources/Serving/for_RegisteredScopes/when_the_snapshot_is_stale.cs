// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Clients.Serving;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Contracts.Resources.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Protocol.Stores.for_EventBackedScopes.given;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Identity.Resources.Serving.for_RegisteredScopes;

public class when_the_snapshot_is_stale : resource_facts
{
    const string Active = "api:read";
    const string Retired = "api:retired";
    const string Configured = "configured:read";
    readonly Clock _clock = new();
    ServiceProvider _services;
    ConfigurationScopeStore _store;
    RegisteredScopes _registered;
    string[] _beforeExpiry;
    string[] _afterExpiry;

    void Establish()
    {
        var row = RegisterScope(RegisterScope(Resource, Active), Retired);
        var readModels = Substitute.For<IReadModels>();
        readModels.GetInstances<ResourceRegistration>().Returns([row]);
        var eventStore = Substitute.For<IEventStore>();
        var retirement = new AppendedEvent(Context, new ResourceScopeRetirementRecorded(Retired, DateTimeOffset.UnixEpoch, FactId.New()));
        var eventType = new EventType(nameof(ResourceScopeRetirementRecorded), 1);
        eventStore.EventTypes.GetEventTypeFor(typeof(ResourceScopeRetirementRecorded)).Returns(eventType);
        eventStore.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: Arg.Is<IEnumerable<EventType>>(types => types.SequenceEqual(new[] { eventType })))
            .Returns(ImmutableList.Create(retirement));
        _services = new ServiceCollection().AddSingleton(eventStore).AddSingleton(readModels).BuildServiceProvider();
        var resources = Substitute.For<IResourceCatalog>();
        resources.All.Returns([]);
        _registered = new(_services, resources, NullLogger<RegisteredScopes>.Instance, _clock);
        var configured = Substitute.For<IProtocolCatalog>();
        configured.Scopes.Returns(ScopeDescriptors.Group([("configured-api", Configured, null)]));
        _store = new(new ServedProtocolCatalog(configured, Substitute.For<IRegisteredClients>(), _registered));
    }

    async Task Because()
    {
        var token = TestContext.Current.CancellationToken;
        await _registered.Refresh(token);
        _beforeExpiry = await Names(_store.ListAsync(null, null, token));
        _clock.Advance(RegisteredScopesRefresher.SnapshotLifetime + TimeSpan.FromSeconds(1));
        _afterExpiry = await Names(_store.ListAsync(null, null, token));
    }

    [Fact]
    void should_serve_only_the_unretired_registration_from_a_fresh_snapshot() => _beforeExpiry.ShouldEqual([Configured, Active]);

    [Fact]
    void should_serve_only_configuration_after_the_snapshot_expires() => _afterExpiry.ShouldEqual([Configured]);

    void Destroy() => _services.Dispose();

    sealed class Clock : TimeProvider
    {
        long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        internal void Advance(TimeSpan by) => _timestamp += by.Ticks;
    }
}

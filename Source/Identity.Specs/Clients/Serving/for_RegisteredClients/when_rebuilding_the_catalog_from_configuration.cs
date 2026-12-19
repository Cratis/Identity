// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Resources;
using Cratis.Identity.Resources.Serving;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Clients.Serving.for_RegisteredClients;

public class when_rebuilding_the_catalog_from_configuration : Specification
{
    const string RuntimeClientId = "runtime-client";
    const string PreviousConfiguredId = "configured-before-restart";
    const string UpdatedConfiguredId = "configured-after-restart";
    readonly ClientRegistration _runtime = new(Guid.NewGuid())
    {
        ClientId = new(RuntimeClientId),
        Configuration = new() { ApplicationType = ClientApplicationType.Native, RedirectUris = ["http://127.0.0.1/callback"] },
        LastAppliedSequenceNumber = 4UL
    };
    ServiceProvider _services;
    IReadOnlyList<ClientApplication> _before;
    IReadOnlyList<ClientApplication> _after;

    void Establish()
    {
        var readModels = Substitute.For<IReadModels>();
        readModels.GetInstances<ClientRegistration>().Returns([_runtime]);
        var events = Substitute.For<IEventStore>();
        events.EventLog.GetTailSequenceNumber(_runtime.Id, filterEventTypes: Arg.Any<IEnumerable<EventType>>()).Returns((EventSequenceNumber)4UL);
        events.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: Arg.Any<IEnumerable<EventType>>())
            .Returns(ImmutableList<AppendedEvent>.Empty);
        _services = new ServiceCollection().AddSingleton(events).AddSingleton(readModels).BuildServiceProvider();
    }

    async Task Because()
    {
        _before = await StartFrom(PreviousConfiguredId);
        _after = await StartFrom(UpdatedConfiguredId);
    }

    [Fact]
    void should_serve_both_runtime_and_configured_clients_at_startup() =>
        _before.Select(application => application.ClientId).ShouldContainOnly(ClientDescriptors.CratisCli, PreviousConfiguredId, RuntimeClientId);

    [Fact]
    void should_serve_the_runtime_client_alongside_the_refreshed_configuration() =>
        _after.Select(application => application.ClientId).ShouldContainOnly(ClientDescriptors.CratisCli, UpdatedConfiguredId, RuntimeClientId);

    [Fact]
    void should_keep_the_runtime_clients_application_identity_across_restarts() =>
        _after.Single(application => application.ClientId == RuntimeClientId).Id
            .ShouldEqual(_before.Single(application => application.ClientId == RuntimeClientId).Id);

    async Task<IReadOnlyList<ClientApplication>> StartFrom(string configuredClientId)
    {
        var options = Options.Create(new IdentityOptions
        {
            DeviceGrant = new() { Enabled = true, Clients = [new() { ClientId = configuredClientId }] }
        });
        var resources = new ResourceCatalog(options);
        var descriptors = new ClientDescriptors(resources, options);
        var configured = new ConfigurationProtocolCatalog(descriptors, resources);
        var registered = new RegisteredClients(_services, descriptors, NullLogger<RegisteredClients>.Instance, TimeProvider.System);
        await registered.Refresh(TestContext.Current.CancellationToken);
        var scopes = Substitute.For<IRegisteredScopes>();
        scopes.Scopes.Returns([]);
        return new ServedProtocolCatalog(configured, registered, scopes).Applications;
    }

    void Destroy() => _services?.Dispose();
}

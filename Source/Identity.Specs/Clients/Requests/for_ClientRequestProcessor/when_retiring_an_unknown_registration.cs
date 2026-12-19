// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Resources;
using Microsoft.Extensions.Options;
using static Cratis.Identity.Clients.Requests.for_ClientRequestProcessor.given.RequestJournal;

namespace Cratis.Identity.Clients.Requests.for_ClientRequestProcessor;

public class when_retiring_an_unknown_registration : Specification
{
    readonly Guid _configuredProtocolId = Guid.NewGuid();
    readonly given.RequestJournal _journal = new();
    ConfigurationApplicationStore _store;
    ClientApplication? _configured;
    string? _refusal;

    void Establish()
    {
        var options = Options.Create(new IdentityOptions
        {
            DeviceGrant = new() { Enabled = true, Clients = [new() { ClientId = _configuredProtocolId.ToString() }] }
        });
        var resources = new ResourceCatalog(options);
        _store = new(new ConfigurationProtocolCatalog(new ClientDescriptors(resources, options), resources));
    }

    async Task Because()
    {
        var request = new ClientRetirementRequested(new(_configuredProtocolId), "owner");
        _refusal = await _journal.Processor.Retire(Delivery, request, () => ["owner"]);
        await _journal.Processor.Retire(Delivery, request, () => throw new InvalidOperationException());
        _configured = await _store.FindByClientIdAsync(_configuredProtocolId.ToString(), TestContext.Current.CancellationToken);
    }

    [Fact] void should_refuse_a_configured_client_id_used_as_a_runtime_registration_id() => _refusal.ShouldEqual("client_not_active");

    [Fact]
    void should_append_only_the_refusal_receipt_even_when_redelivered()
    {
        var receipt = (ProductClientRequestProcessed)_journal.Committed.Single().Content;
        receipt.Outcome.ShouldEqual("client_not_active");
    }

    [Fact]
    void should_keep_serving_the_configured_client_without_a_runtime_registration()
    {
        _configured.ShouldNotBeNull();
        _configured.Registration.ShouldBeNull();
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Resources;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Clients.Requests;

/// <summary>
/// Carries out the client requests a product publishes. When <c language="text">Identity:ClientRequests:SourceStore</c> names the product's event
/// store, this subscribes to that store's outbox and acts on <see cref="ClientRegistrationRequested"/> and
/// <see cref="ClientRetirementRequested"/> through <see cref="ClientRequestDecisions"/>, so no service writes into another's store.
/// </summary>
/// <remarks>
/// The store name is configuration, not a constant, because one Cratis Identity image serves several products, so the observer is
/// registered at startup instead of being discovered. Request outcomes are recorded before the inbox delivery is acknowledged.
/// </remarks>
/// <param name="configuration">The configuration holding the source store name.</param>
/// <param name="chronicleClient">The Chronicle client, from which Cratis Identity's own event store is resolved once at startup.</param>
/// <param name="options">The Cratis Identity options holding the security owners.</param>
/// <param name="descriptors">The configured clients, whose ids cannot be registered at runtime.</param>
/// <param name="resources">The resources and scopes Cratis Identity serves.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class ProductClientRequests(
    IConfiguration configuration,
    IChronicleClient chronicleClient,
    IOptions<IdentityOptions> options,
    ClientDescriptors descriptors,
    IResourceCatalog resources,
    ILogger<ProductClientRequests> logger) : IHostedService
{
    /// <summary>The configuration key naming the product's event store.</summary>
    public const string SourceStoreKey = "Identity:ClientRequests:SourceStore";

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var source = configuration[SourceStoreKey];
        var own = configuration["Cratis:Chronicle:EventStore"];
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(own))
        {
            return;
        }

        // The ambient event store is scoped to a request, which a hosted service never has, so the store is addressed by name.
        var sourceNamespace = EventStoreNamespaceName.Default;
        var eventStore = await chronicleClient.GetEventStore(own, EventStoreNamespaceName.Default);
        var inbox = EventSequenceId.InboxPrefix + source;
        var processor = new ClientRequestProcessor(new ClientRequestJournal(eventStore.EventLog, eventStore.EventTypes));

        await eventStore.Subscriptions.Subscribe(
            $"identity-client-requests-{source}",
            source,
            subscription => subscription.WithEventType<ClientRegistrationRequested>().WithEventType<ClientRetirementRequested>());

        await eventStore.Reactors.Register(
            "identity-client-requests",
            reactor => reactor
                .OnEventSequence(inbox)
                .On<ClientRegistrationRequested>((request, context) => Register(processor, Delivery(context), request))
                .On<ClientRetirementRequested>((request, context) => Retire(processor, Delivery(context), request)));
        LogListening(source);

        ClientRequestDelivery Delivery(EventContext context) => new(source, sourceNamespace.Value, inbox, context.SequenceNumber.Value, context.Occurred);
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    async Task Register(ClientRequestProcessor processor, ClientRequestDelivery delivery, ClientRegistrationRequested request)
    {
        var refusal = await processor.Register(delivery, request, (id, at) => ClientRequestDecisions.ForRegistration(
            request,
            [.. options.Value.SecurityOwners],
            descriptors.All().Select(descriptor => descriptor.ClientId).OfType<string>().ToHashSet(StringComparer.Ordinal),
            resources.All.SelectMany(resource => resource.Scopes).Select(scope => scope.Name).ToHashSet(StringComparer.Ordinal),
            id,
            at));
        if (refusal is not null)
        {
            LogRefused("registration", request.ClientId, refusal, delivery.Position);
        }
    }

    async Task Retire(ClientRequestProcessor processor, ClientRequestDelivery delivery, ClientRetirementRequested request)
    {
        var refusal = await processor.Retire(delivery, request, () => [.. options.Value.SecurityOwners]);
        if (refusal is not null)
        {
            LogRefused("retirement", request.RegistrationId.Value.ToString(), refusal, delivery.Position);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Listening for client requests from the '{Store}' event store.")]
    partial void LogListening(string store);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refused a client {Kind} request for '{Subject}' ({Reason}, inbox sequence number {SequenceNumber}).")]
    partial void LogRefused(string kind, string subject, string reason, ulong sequenceNumber);
}

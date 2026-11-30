// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Identity.Clients.Requests;
using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Realm;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.Integration.for_ProductClientRequests;

[Collection(IdentityCollection.Name)]
public class when_the_same_delivery_is_processed_concurrently(IdentityHost host)
{
    [Fact]
    async Task should_commit_one_registration_and_one_retirement_with_their_receipts()
    {
        using var realm = IdentityRealmScope.Begin();
        await using var scope = host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
        var log = store.EventLog;
        var first = new ClientRequestProcessor(new ClientRequestJournal(log, store.EventTypes));
        var second = new ClientRequestProcessor(new ClientRequestJournal(log, store.EventTypes));
        var run = Guid.NewGuid().ToString("N");
        var delivery = new ClientRequestDelivery($"product-{run}", "default", $"inbox-product-{run}", 1, DateTimeOffset.UnixEpoch.AddDays(1));
        var request = new ClientRegistrationRequested($"client-{run}", ["http://127.0.0.1:5432/callback"], ["openid"], "owner");
        var owners = new[] { "owner" };
        var reserved = new HashSet<string>(StringComparer.Ordinal);
        var scopes = new HashSet<string>(StringComparer.Ordinal) { "openid" };
        ClientRequestOutcome Decide(ClientRegistrationId id, DateTimeOffset at) =>
            ClientRequestDecisions.ForRegistration(request, owners, reserved, scopes, id, at);
        await Task.WhenAll(
            Catch.Exception(() => first.Register(delivery, request, Decide)),
            Catch.Exception(() => second.Register(delivery, request, Decide)));
        await first.Register(delivery, request, (_, _) => throw new InvalidOperationException("The outcome should already be committed."));

        var retirementDelivery = delivery with { Position = 2, Occurred = delivery.Occurred.AddSeconds(1) };
        var retirement = new ClientRetirementRequested(delivery.RegistrationId, "owner");
        await Task.WhenAll(
            Catch.Exception(() => first.Retire(retirementDelivery, retirement, () => owners)),
            Catch.Exception(() => second.Retire(retirementDelivery, retirement, () => owners)));
        await first.Retire(retirementDelivery, retirement, () => throw new InvalidOperationException("The outcome should already be committed."));

        var registrationStream = new EventSourceId(delivery.RegistrationId.Value.ToString());
        var facts = await Read(log, registrationStream);
        facts.Count(item => item.Content is ClientRegistered).ShouldEqual(1);
        facts.Count(item => item.Content is ClientRedirectUrisChanged).ShouldEqual(1);
        facts.Count(item => item.Content is ClientRetired).ShouldEqual(1);
        (await Read(log, delivery.ReceiptStream)).Single().Content.ShouldBeOfExactType<ProductClientRequestProcessed>();
        (await Read(log, retirementDelivery.ReceiptStream)).Single().Content.ShouldBeOfExactType<ProductClientRequestProcessed>();
    }

    static async Task<IEnumerable<AppendedEvent>> Read(IEventSequence log, EventSourceId stream) =>
        (await log.GetPage(EventSequencePageRequest.Forward(null, 8, new(EventSourceId: stream)))).Events;
}

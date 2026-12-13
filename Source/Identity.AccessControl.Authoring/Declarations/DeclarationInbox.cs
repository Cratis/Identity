// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventStoreSubscriptions;
using Cratis.Chronicle.Reactors;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Authoring.Declarations;

/// <summary>
/// Receives what products declare: subscribes the operator's store to the outbox of every store in
/// <see cref="AccessControlAuthoringOptions.DeclarationStores"/>, and records each <see cref="AccessControlDeclared"/> that
/// arrives in the operator's event log, under the product, so <see cref="ProductAccess"/> knows the declared roles.
/// </summary>
/// <remarks>
/// A declaration is recorded once however often it is delivered: its idempotency key is derived from the store it came from,
/// the product, when it occurred and its content. The inbox is not replayable: replaying it would only record again what is
/// recorded.
/// </remarks>
/// <param name="options">The authoring options.</param>
public class DeclarationInbox(IOptions<AccessControlAuthoringOptions> options)
{
    readonly HashSet<string> _observed = [];
    readonly HashSet<string> _subscribed = [];
    readonly Lock _lock = new();

    /// <summary>
    /// Gets the identity of the subscription to a product's store.
    /// </summary>
    /// <param name="productStore">The product's store.</param>
    /// <returns>The subscription id.</returns>
    public static EventStoreSubscriptionId SubscriptionFor(string productStore) => new($"access-control-declarations-{productStore}");

    /// <summary>
    /// Gets the identity of the inbox reactor for a product's store.
    /// </summary>
    /// <param name="productStore">The product's store.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId InboxFor(string productStore) => new($"Cratis.Identity.AccessControl.Authoring.Declarations.DeclarationInbox.{productStore}");

    /// <summary>
    /// Derives the idempotency key of a declaration: the same for every copy that is delivered.
    /// </summary>
    /// <param name="declaration">The declaration.</param>
    /// <param name="context">The context of the declaration in the inbox.</param>
    /// <param name="productStore">The store it came from.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey KeyFor(AccessControlDeclared declaration, EventContext context, string productStore)
    {
        var identity = string.Join(
            '\n',
            productStore,
            context.EventSourceId.Value,
            context.Occurred.UtcTicks.ToString(CultureInfo.InvariantCulture),
            JsonSerializer.Serialize(declaration));
        return new($"access-control-declaration-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))}");
    }

    /// <summary>
    /// Observes the inbox of every product store, unless it already does, and subscribes to the stores.
    /// </summary>
    /// <param name="eventStore">The operator's store, in its default namespace.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Connect(IEventStore eventStore)
    {
        foreach (var productStore in options.Value.DeclarationStores.Where(store => !string.IsNullOrWhiteSpace(store)))
        {
            if (Begin(_observed, productStore))
            {
                var store = productStore;
                await eventStore.Reactors.Register(InboxFor(store), reactor => reactor
                    .OnEventSequence(new EventSequenceId($"{EventSequenceId.InboxPrefix}{store}"))
                    .NotReplayable()
                    .On<AccessControlDeclared>((declaration, context) => Record(eventStore, declaration, context, store)));
            }

            if (Begin(_subscribed, productStore))
            {
                await eventStore.Subscriptions.Subscribe(
                    SubscriptionFor(productStore),
                    productStore,
                    subscription => subscription.WithEventType(eventStore.EventTypes.GetEventTypeFor(typeof(AccessControlDeclared)).Id));
            }
        }
    }

    static async Task Record(IEventStore eventStore, AccessControlDeclared declaration, EventContext context, string productStore)
    {
        if (!Guid.TryParse(context.EventSourceId.Value, out _))
        {
            return;
        }

        var result = await eventStore.EventLog.AppendOnce(
            context.EventSourceId,
            new AccessControlDeclaredReceived(declaration),
            KeyFor(declaration, context, productStore),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);

        if (!result.IsSuccess && !result.WasAlreadyAppended)
        {
            throw new DeclarationNotRecorded(productStore, context.EventSourceId.Value);
        }
    }

    bool Begin(HashSet<string> done, string store)
    {
        lock (_lock)
        {
            return done.Add(store);
        }
    }
}

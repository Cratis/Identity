// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventStoreSubscriptions;
using Cratis.Chronicle.Reactors;
using Cratis.Identity.AccessControl.Configuration;

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// Records the operator's decisions in the product's event store: subscribes the product's store to the outbox of every
/// operator store, for the decisions addressed to the product, and records each decision that arrives in the inbox.
/// </summary>
/// <remarks>
/// <para>
/// A decision about a tenant is recorded in the namespace the tenant names; a decision about machine callers in the default
/// namespace. A decision about a tenant the product does not have is logged and skipped: a decision never creates a tenant.
/// </para>
/// <para>
/// The forwarder delivers at least once, so each decision is recorded with an idempotency key derived from the decision
/// itself, and every copy yields one record. The decision keeps when the operator took it, so the newest wins whatever
/// order decisions arrive in. The inbox is not replayable: replaying it would only record again what is recorded.
/// </para>
/// <para>
/// The product's store is opened registering its event types only: the Identity host's own reactors, reducers and
/// projections are never registered in a product's store.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="logger">The logger.</param>
public class AccessControlInbox(IChronicleClient client, ILogger<AccessControlInbox> logger)
{
    readonly HashSet<string> _observed = [];
    readonly HashSet<string> _subscribed = [];
    readonly Lock _lock = new();

    /// <summary>
    /// Gets the decisions a product receives, and subscribes to.
    /// </summary>
    public static IReadOnlyList<Type> Decisions { get; } =
    [
        typeof(RoleAssignedToMember),
        typeof(RoleWithdrawnFromMember),
        typeof(GroupDefined),
        typeof(GroupRenamed),
        typeof(GroupRemoved),
        typeof(MemberAddedToGroup),
        typeof(MemberRemovedFromGroup),
        typeof(RoleAssignedToGroup),
        typeof(RoleWithdrawnFromGroup),
        typeof(RoleAssignedToSystem),
        typeof(RoleWithdrawnFromSystem),
        typeof(ProductOwnerSet)
    ];

    /// <summary>
    /// Gets the identity of the subscription of a product's store to an operator store.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="operatorStore">The operator store.</param>
    /// <returns>The subscription id.</returns>
    public static EventStoreSubscriptionId SubscriptionFor(Guid product, string operatorStore) => new($"access-control-{product:D}-{operatorStore}");

    /// <summary>
    /// Gets the identity of the inbox reactor of a product for an operator store.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="operatorStore">The operator store.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId InboxFor(Guid product, string operatorStore) => new($"Cratis.Identity.AccessControl.Receiving.AccessControlInbox.{product:D}.{operatorStore}");

    /// <summary>
    /// Derives the idempotency key of a decision: the same for every copy the forwarder delivers.
    /// </summary>
    /// <param name="decision">The decision.</param>
    /// <param name="context">The context of the decision in the inbox.</param>
    /// <param name="operatorStore">The operator store it came from.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey KeyFor(object decision, EventContext context, string operatorStore)
    {
        var identity = string.Join(
            '\n',
            operatorStore,
            context.EventSourceId.Value,
            decision.GetType().FullName,
            context.Occurred.UtcTicks.ToString(CultureInfo.InvariantCulture),
            context.CorrelationId.Value.ToString("D"),
            JsonSerializer.Serialize(decision, decision.GetType()));
        return new($"access-control-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))}");
    }

    /// <summary>
    /// Gets the tenant a decision is about.
    /// </summary>
    /// <param name="decision">The decision.</param>
    /// <returns>The tenant, or <see langword="null"/> for a decision about machine callers or about the product.</returns>
    public static TenantId? TenantOf(object decision) => decision switch
    {
        RoleAssignedToMember e => e.Tenant,
        RoleWithdrawnFromMember e => e.Tenant,
        GroupDefined e => e.Tenant,
        GroupRenamed e => e.Tenant,
        GroupRemoved e => e.Tenant,
        MemberAddedToGroup e => e.Tenant,
        MemberRemovedFromGroup e => e.Tenant,
        RoleAssignedToGroup e => e.Tenant,
        RoleWithdrawnFromGroup e => e.Tenant,
        _ => null
    };

    /// <summary>
    /// Observes the inbox of every operator store of a product and subscribes its store to them, unless it already does.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>An awaitable task.</returns>
    public async Task Connect(AccessControlProductOptions product)
    {
        var eventStore = await client.GetEventStore(product.EventStore, EventStoreNamespaceName.Default, RegistrationMode.EventTypesOnly);
        foreach (var operatorStore in product.OperatorStoresOrDefault())
        {
            var key = $"{product.Product:D}/{operatorStore}";
            if (Begin(_observed, key))
            {
                await eventStore.Reactors.Register(InboxFor(product.Product, operatorStore), reactor => reactor
                    .OnEventSequence(new EventSequenceId($"{EventSequenceId.InboxPrefix}{operatorStore}"))
                    .NotReplayable()
                    .Subscribe((decision, context) => Record(product, decision, context, operatorStore)));
            }

            if (Begin(_subscribed, key))
            {
                await eventStore.Subscriptions.Subscribe(
                    SubscriptionFor(product.Product, operatorStore),
                    operatorStore,
                    subscription =>
                    {
                        foreach (var decision in Decisions)
                        {
                            subscription.WithEventType(eventStore.EventTypes.GetEventTypeFor(decision).Id);
                        }

                        subscription.ForAudience(product.Product.ToString("D"));
                    });
            }
        }
    }

    /// <summary>
    /// Records one decision that arrived in the inbox.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="decision">The decision.</param>
    /// <param name="context">The context of the decision in the inbox.</param>
    /// <param name="operatorStore">The operator store it came from.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="DecisionNotRecorded">The product's store refused the decision; the inbox delivers it again.</exception>
    public async Task Record(AccessControlProductOptions product, object decision, EventContext context, string operatorStore)
    {
        var name = decision.GetType().Name;
        if (!Decisions.Contains(decision.GetType()))
        {
            return;
        }

        if (!string.Equals(context.EventSourceId.Value, product.Product.ToString("D"), StringComparison.OrdinalIgnoreCase))
        {
            logger.ForAnotherProduct(name, operatorStore, context.EventSourceId.Value);
            return;
        }

        var @namespace = EventStoreNamespaceName.Default;
        if (TenantOf(decision) is { } tenant)
        {
            var inbox = await client.GetEventStore(product.EventStore, EventStoreNamespaceName.Default, RegistrationMode.EventTypesOnly);
            var found = (await inbox.GetNamespaces()).Where(candidate => string.Equals(candidate.Value, tenant.Value, StringComparison.Ordinal)).Take(2).ToArray();
            if (found.Length != 1)
            {
                logger.UnknownTenant(name, operatorStore, tenant.Value);
                return;
            }

            @namespace = found[0];
        }

        var store = await client.GetEventStore(product.EventStore, @namespace, RegistrationMode.EventTypesOnly);
        var result = await store.EventLog.AppendOnce(
            context.EventSourceId,
            ReceivedDecisions.Record(decision),
            KeyFor(decision, context, operatorStore),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);

        if (result.WasAlreadyAppended)
        {
            logger.AlreadyRecorded(name, @namespace.Value, operatorStore);
            return;
        }

        if (!result.IsSuccess)
        {
            throw new DecisionNotRecorded(name, @namespace.Value, operatorStore);
        }
    }

    bool Begin(HashSet<string> done, string key)
    {
        lock (_lock)
        {
            return done.Add(key);
        }
    }
}

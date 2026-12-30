// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Microsoft.Extensions.Logging;

namespace Cratis.Identity.AccessControl.Authoring.Publishing;

/// <summary>
/// Publishes every access control decision to the products, in the order it was taken: appends it to the outbox of the
/// operator's store, in its default namespace, under the product as event source and addressed to the product.
/// </summary>
/// <remarks>
/// <para>
/// It is one reactor for every decision, so an assignment and a withdrawal of the same role can not be published in the
/// wrong order by two observers. It is not <c language="csharp">[OnceOnly]</c>: each delivery carries an idempotency key,
/// so a redelivery or a replay appends nothing a second time.
/// </para>
/// <para>
/// It publishes only from the operator's own store (<see cref="ChronicleClientOptions.EventStore"/>). A host that also
/// receives decisions as a product records them in the product's store, and those are never published again.
/// </para>
/// </remarks>
/// <param name="client">The Chronicle client, to reach the outbox.</param>
/// <param name="chronicle">The Chronicle client options, which name the operator's store.</param>
/// <param name="logger">The logger.</param>
[Reactor(Id)]
public class AccessControlOutbox(IChronicleClient client, IOptions<ChronicleClientOptions> chronicle, ILogger<AccessControlOutbox> logger) : IReactor
{
    /// <summary>
    /// The stable identity of the reactor; its position in the event log and its idempotency keys hang on it.
    /// </summary>
    public const string Id = "Cratis.Identity.AccessControl.Authoring.Publishing.AccessControlOutbox";

    /// <summary>
    /// Publishes a role assigned to a member.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Assigned(RoleAssignedToMemberDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a role withdrawn from a member.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Withdrawn(RoleWithdrawnFromMemberDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a group defined.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Defined(GroupDefinedDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a group renamed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Renamed(GroupRenamedDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a group removed.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Removed(GroupRemovedDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a member added to a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Added(MemberAddedToGroupDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a member removed from a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task Left(MemberRemovedFromGroupDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a role assigned to a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task GroupAssigned(RoleAssignedToGroupDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a role withdrawn from a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task GroupWithdrawn(RoleWithdrawnFromGroupDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a role assigned to machine callers.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task SystemAssigned(RoleAssignedToSystemDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes a role withdrawn from machine callers.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task SystemWithdrawn(RoleWithdrawnFromSystemDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    /// <summary>
    /// Publishes the decision of which tenant owns the product.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="context">The context of the event.</param>
    /// <param name="delivery">The delivery being handled.</param>
    /// <returns>An awaitable task.</returns>
    public Task OwnerSet(ProductOwnerSetDecided @event, EventContext context, ReactorDelivery delivery) => Publish(@event.Decision, context, delivery);

    async Task Publish(object decision, EventContext context, ReactorDelivery delivery)
    {
        if (context.EventStore != chronicle.Value.EventStore)
        {
            return;
        }

        var eventStore = await client.GetEventStore(context.EventStore, EventStoreNamespaceName.Default);
        using var routingAudience = EventTags.Audience(context.EventSourceId.Value);
        var result = await eventStore.GetEventSequence(EventSequenceId.Outbox).AppendOnce(
            context.EventSourceId,
            decision,
            delivery.IdempotencyKeyFor(nameof(Publish)),
            correlationId: context.CorrelationId,
            occurred: context.Occurred);

        if (result.HasIdempotencyConflicts)
        {
            logger.AlreadyPublishedDifferently(decision.GetType().Name, context.EventSourceId.Value);
            return;
        }

        if (!result.IsSuccess)
        {
            throw new PublicationRefused(decision.GetType(), context.EventSourceId.Value, result.Errors.Count(), result.ConstraintViolations.Count());
        }
    }
}

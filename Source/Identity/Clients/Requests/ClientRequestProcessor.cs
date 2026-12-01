// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text.Json;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;
using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Contracts.Clients.Events;

namespace Cratis.Identity.Clients.Requests;

/// <summary>Applies client changes and their receipt in the same Chronicle transaction.</summary>
/// <param name="journal">Identity's authoritative request journal.</param>
internal sealed class ClientRequestProcessor(IClientRequestJournal journal)
{
    const string Accepted = "accepted";
    const string AlreadyReserved = "client_id_already_reserved";

    /// <summary>Registers the requested client, or commits a refusal without changing a client.</summary>
    /// <param name="delivery">The trusted inbox delivery.</param>
    /// <param name="request">The registration request.</param>
    /// <param name="decide">Evaluates current registration policy only for an unprocessed delivery.</param>
    /// <returns>A committed refusal reason, or null for acceptance or replay.</returns>
    /// <exception cref="InvalidOperationException">The delivery cannot be reconciled or committed.</exception>
    public async Task<string?> Register(
        ClientRequestDelivery delivery,
        ClientRegistrationRequested request,
        Func<ClientRegistrationId, DateTimeOffset, ClientRequestOutcome> decide)
    {
        var content = ContentIdentity("registration/v1", request);
        if (await AlreadyProcessed(delivery.ReceiptStream, content))
        {
            return null;
        }

        var outcome = decide(delivery.RegistrationId, delivery.Occurred);
        var result = await Append(delivery.ReceiptStream, content, outcome);
        if (Committed(result, outcome))
        {
            return outcome.Refusal;
        }

        if (outcome.Accepted && await IsReservedClientId(result, request.ClientId))
        {
            return await Commit(delivery.ReceiptStream, content, ClientRequestOutcome.Refuse(AlreadyReserved));
        }

        throw NotCommitted(delivery);
    }

    /// <summary>Retires the requested runtime client, or commits a refusal without changing a client.</summary>
    /// <param name="delivery">The trusted inbox delivery.</param>
    /// <param name="request">The retirement request.</param>
    /// <param name="securityOwners">Reads current owners only for an unprocessed delivery.</param>
    /// <returns>A committed refusal reason, or null for acceptance or replay.</returns>
    /// <exception cref="InvalidOperationException">The delivery cannot be reconciled or committed.</exception>
    public async Task<string?> Retire(ClientRequestDelivery delivery, ClientRetirementRequested request, Func<IReadOnlyCollection<string>> securityOwners)
    {
        var content = ContentIdentity("retirement/v1", request);
        if (await AlreadyProcessed(delivery.ReceiptStream, content))
        {
            return null;
        }

        var owners = securityOwners();
        if (ClientRequestDecisions.RefuseNonOwner(request.RequestedBy, owners) is { } denial)
        {
            return await Commit(delivery.ReceiptStream, content, denial);
        }

        var stream = new EventSourceId(request.RegistrationId.Value.ToString());
        var lifecycle = new[] { journal.EventTypeFor<ClientRegistered>(), journal.EventTypeFor<ClientRetired>() };
        var page = await journal.Read(EventSequencePageRequest.Backward(null, 1, new(EventSourceId: stream, EventTypes: lifecycle)));
        var latest = page.Events.SingleOrDefault();
        var outcome = RetirementOutcome(delivery, request, owners, latest);
        if (!outcome.Accepted)
        {
            return await Commit(delivery.ReceiptStream, content, outcome);
        }

        var guards = new Dictionary<EventSourceId, ConcurrencyScope>
        {
            [stream] = new(latest!.Context.SequenceNumber, stream, EventTypes: lifecycle)
        };
        return await Commit(delivery.ReceiptStream, content, outcome, guards);
    }

    static ClientRequestOutcome RetirementOutcome(
        ClientRequestDelivery delivery,
        ClientRetirementRequested request,
        IReadOnlyCollection<string> owners,
        AppendedEvent? latest) => latest switch
        {
            null => ClientRequestOutcome.Refuse("client_not_active"),
            { Content: ClientRegistered } => ClientRequestDecisions.ForRetirement(request, owners, false, delivery.Occurred),
            { Content: ClientRetired } => ClientRequestDecisions.ForRetirement(request, owners, true, delivery.Occurred),
            _ => throw NotCommitted(delivery)
        };

    static string ContentIdentity<T>(string kind, T request) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { kind, request })));

    static bool Committed(AppendManyResult result, ClientRequestOutcome outcome) =>
        result.IsSuccess && !result.IdempotencyConflicts.Any() && result.SequenceNumbers.Count() == outcome.Events.Count + 1;

    static InvalidOperationException NotCommitted(ClientRequestDelivery delivery) =>
        new($"The product client request at inbox position {delivery.Position} did not commit.");

    static bool HasOtherAppendFailures(AppendManyResult result) =>
        result.Errors.Any() || result.ConcurrencyViolations.Any() || result.IdempotencyConflicts.Any();

    async Task<bool> AlreadyProcessed(EventSourceId stream, string content)
    {
        var page = await journal.Read(EventSequencePageRequest.Forward(null, 2, new(EventSourceId: stream, EventTypes: [journal.EventTypeFor<ProductClientRequestProcessed>()])));
        return page.Events.ToArray() switch
        {
            [] => false,
            [{ Content: ProductClientRequestProcessed receipt }] when receipt.ContentIdentity == content => true,
            _ => throw new InvalidOperationException("The committed product client request receipt conflicts with the delivery.")
        };
    }

    async Task<bool> IsReservedClientId(AppendManyResult result, string clientId)
    {
        if (HasOtherAppendFailures(result) || FindClientIdCollision(result) is not { } violation)
        {
            return false;
        }

        var page = await journal.Read(new(
            violation.SequenceNumber,
            1,
            Until: violation.SequenceNumber,
            Filter: new(EventTypes: [journal.EventTypeFor<ClientRegistered>()])));
        return page.Events.SingleOrDefault()?.Content is ClientRegistered committed && committed.ClientId == clientId;
    }

    ConstraintViolation? FindClientIdCollision(AppendManyResult result) =>
        result.ConstraintViolations.ToArray() is
            [{ ConstraintType: ConstraintType.Unique, ConstraintName.Value: "unique-client-id" } violation] &&
        violation.EventTypeId == journal.EventTypeFor<ClientRegistered>().Id ? violation : null;

    Task<AppendManyResult> Append(
        EventSourceId stream,
        string content,
        ClientRequestOutcome outcome,
        IDictionary<EventSourceId, ConcurrencyScope>? guards = null) =>
        journal.Append([.. outcome.Events, new(stream, new ProductClientRequestProcessed(content, outcome.Refusal ?? Accepted))], guards);

    async Task<string?> Commit(
        EventSourceId stream,
        string content,
        ClientRequestOutcome outcome,
        IDictionary<EventSourceId, ConcurrencyScope>? guards = null)
    {
        var result = await Append(stream, content, outcome, guards);
        return Committed(result, outcome) ? outcome.Refusal : throw new InvalidOperationException("The product client request outcome did not commit.");
    }
}

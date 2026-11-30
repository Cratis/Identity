// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Contracts.Clients.Events;

namespace Cratis.Identity.Clients.Requests.for_ClientRequestProcessor.given;

internal sealed class RequestJournal : IClientRequestJournal
{
    internal static readonly ClientRequestDelivery Delivery = new("product", "default", "inbox-product", 12, DateTimeOffset.UnixEpoch.AddDays(1));
    internal static readonly ClientRegistrationRequested Registration = new("test-client", ["http://127.0.0.1:5432/callback"], [], "owner");

    internal List<AppendedEvent> Committed { get; } = [];
    internal List<EventForEventSourceId[]> Attempts { get; } = [];
    internal Queue<AppendManyResult> Failures { get; } = new();
    internal ClientRequestProcessor Processor => new(this);

    internal static ClientRequestOutcome Register(ClientRegistrationId id, DateTimeOffset at) =>
        ClientRequestDecisions.ForRegistration(Registration, ["owner"], new HashSet<string>(), new HashSet<string>(), id, at);

    internal static EventType TypeOf(Type type) => new(type.Name, 1, false);

    internal ClientRegistrationId SeedRegistration(string clientId)
    {
        var id = ClientRegistrationId.New();
        var outcome = ClientRequestDecisions.ForRegistration(
            Registration with { ClientId = clientId },
            ["owner"],
            new HashSet<string>(),
            new HashSet<string>(),
            id,
            DateTimeOffset.UnixEpoch);
        foreach (var item in outcome.Events)
        {
            Append(item);
        }

        return id;
    }

    EventType IClientRequestJournal.EventTypeFor<T>() => TypeOf(typeof(T));

    Task<EventSequencePage> IClientRequestJournal.Read(EventSequencePageRequest request)
    {
        var filter = request.Filter;
        var events = Committed.Where(item =>
            (filter?.EventSourceId is null || item.Context.EventSourceId == filter.EventSourceId) &&
            (filter?.EventTypes is null || filter.EventTypes.Contains(item.Context.EventType)) &&
            (request.From is null || item.Context.SequenceNumber.Value >= request.From.Value) &&
            (request.Until is null || item.Context.SequenceNumber.Value <= request.Until.Value));
        return Task.FromResult(new EventSequencePage(
            (request.Direction == EventSequenceReadDirection.Backward ? events.Reverse() : events).Take(request.Count).ToImmutableList(),
            null));
    }

    Task<AppendManyResult> IClientRequestJournal.Append(IEnumerable<EventForEventSourceId> events, IDictionary<EventSourceId, ConcurrencyScope>? guards)
    {
        var batch = events.ToArray();
        Attempts.Add(batch);
        return Task.FromResult(Failures.TryDequeue(out var failure) ? failure : new() { SequenceNumbers = batch.Select(Append).ToArray() });
    }

    EventSequenceNumber Append(EventForEventSourceId item)
    {
        EventSequenceNumber position = (ulong)Committed.Count;
        var context = EventContext.Empty with
        {
            EventSourceId = item.EventSourceId,
            EventType = TypeOf(item.Event.GetType()),
            SequenceNumber = position
        };
        Committed.Add(new(context, item.Event));
        return position;
    }
}

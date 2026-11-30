// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;

namespace Cratis.Identity.Clients.Requests;

/// <summary>Stores delivery outcomes in Identity's Chronicle event log.</summary>
/// <param name="log">Identity's authoritative event log.</param>
/// <param name="eventTypes">The event type registry for this log.</param>
internal sealed class ClientRequestJournal(IEventSequence log, IEventTypes eventTypes) : IClientRequestJournal
{
    /// <inheritdoc/>
    public EventType EventTypeFor<T>() => eventTypes.GetEventTypeFor(typeof(T));

    /// <inheritdoc/>
    public Task<EventSequencePage> Read(EventSequencePageRequest request) => log.GetPage(request);

    /// <inheritdoc/>
    public Task<AppendManyResult> Append(IEnumerable<EventForEventSourceId> events, IDictionary<EventSourceId, ConcurrencyScope>? guards) =>
        log.AppendMany(events, concurrencyScopes: guards);
}

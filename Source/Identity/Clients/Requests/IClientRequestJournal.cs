// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;

namespace Cratis.Identity.Clients.Requests;

/// <summary>The authoritative reads and atomic writes used to process product deliveries.</summary>
internal interface IClientRequestJournal
{
    /// <summary>Resolves the event shape used in a journal query.</summary>
    /// <typeparam name="T">The compiled event type.</typeparam>
    /// <returns>The registered event type.</returns>
    EventType EventTypeFor<T>();

    /// <summary>Reads committed events without consulting a projection.</summary>
    /// <param name="request">The event position and filters.</param>
    /// <returns>The matching page of committed events.</returns>
    Task<EventSequencePage> Read(EventSequencePageRequest request);

    /// <summary>Appends all events together or none.</summary>
    /// <param name="events">The client facts and receipt to append.</param>
    /// <param name="guards">The client stream versions that must still be current.</param>
    /// <returns>The authoritative append result.</returns>
    Task<AppendManyResult> Append(IEnumerable<EventForEventSourceId> events, IDictionary<EventSourceId, ConcurrencyScope>? guards);
}

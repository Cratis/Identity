// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;

namespace Cratis.Identity.AccessControl.Receiving.for_EventStoreMigration;

public class when_making_the_entry_of_an_event : Specification
{
    static readonly DateTimeOffset _occurred = new(2026, 12, 30, 14, 3, 43, TimeSpan.Zero);
    static readonly object _content = new();

    EventForEventSourceId _entry;

    void Because() => _entry = EventStoreMigration.Entry(
        "DirectIdentity",
        new AppendedEvent(EventContext.Empty with { SequenceNumber = 7UL, Occurred = _occurred, EventSourceId = "account-1" }, _content));

    [Fact] void should_keep_the_event_source() => _entry.EventSourceId.Value.ShouldEqual("account-1");
    [Fact] void should_keep_when_it_occurred() => _entry.Occurred.ShouldEqual(_occurred);
    [Fact] void should_keep_the_content() => _entry.Event.ShouldEqual(_content);
    [Fact] void should_remember_where_it_came_from() => _entry.SourceSequenceNumber.ShouldEqual((EventSequenceNumber)7UL);
    [Fact] void should_key_it_by_the_store_and_position_it_came_from() => _entry.IdempotencyKey!.Value.ShouldEqual("migrated-from:DirectIdentity:7");
}

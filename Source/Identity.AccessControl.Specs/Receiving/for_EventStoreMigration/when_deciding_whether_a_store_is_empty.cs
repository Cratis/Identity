// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Receiving.for_EventStoreMigration;

public class when_deciding_whether_a_store_is_empty : Specification
{
    [Fact] void should_import_into_a_store_nothing_was_appended_to() => EventStoreMigration.IsEmpty(EventSequenceNumber.First).ShouldBeTrue();
    [Fact] void should_not_import_into_a_store_that_holds_events() => EventStoreMigration.IsEmpty(3UL).ShouldBeFalse();
}

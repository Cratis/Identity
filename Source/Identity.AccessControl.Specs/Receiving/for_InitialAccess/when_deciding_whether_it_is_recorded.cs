// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;

namespace Cratis.Identity.AccessControl.Receiving.for_InitialAccess;

public class when_deciding_whether_it_is_recorded : Specification
{
    static readonly IdempotencyKeyConflict _conflict = new(
        new IdempotencyKey("identity-initial-access"),
        EventSequenceNumber.First,
        EventType.Unknown,
        EventTypeGeneration.First,
        IdempotencyConflictReason.Content);

    [Fact] void should_be_recorded_when_it_was_appended() => InitialAccess.IsRecorded(new AppendResult()).ShouldBeTrue();
    [Fact] void should_be_recorded_when_its_key_holds_a_decision_recorded_with_other_content() => InitialAccess.IsRecorded(new AppendResult { IdempotencyConflicts = [_conflict], Errors = [AppendError.Unknown] }).ShouldBeTrue();
    [Fact] void should_not_be_recorded_when_the_append_failed() => InitialAccess.IsRecorded(new AppendResult { Errors = [AppendError.Unknown] }).ShouldBeFalse();
}

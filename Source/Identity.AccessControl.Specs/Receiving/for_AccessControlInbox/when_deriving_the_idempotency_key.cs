// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Receiving.for_AccessControlInbox;

public class when_deriving_the_idempotency_key : Specification
{
    static readonly EventContext _context = EventContext.Empty with { EventSourceId = Examples.Product.Value.ToString("D"), Occurred = Examples.Monday };

    string _first;
    string _again;
    string _other;

    void Because()
    {
        _first = AccessControlInbox.KeyFor(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator), _context, "Direct").Value;
        _again = AccessControlInbox.KeyFor(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator), _context with { SequenceNumber = 42UL }, "Direct").Value;
        _other = AccessControlInbox.KeyFor(new RoleWithdrawnFromMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator), _context, "Direct").Value;
    }

    [Fact] void should_give_every_copy_of_a_decision_the_same_key() => _again.ShouldEqual(_first);

    [Fact] void should_give_another_decision_another_key() => _other.ShouldNotEqual(_first);
}

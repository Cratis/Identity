// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_removing_a_member_from_a_group;

public class and_they_are_in_it : given.an_access_administrator
{
    void Establish()
    {
        Seed(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday.AddDays(-1), Examples.Operator), new MemberAddedToGroup(Examples.Acme, Examples.Engineers, Examples.Grace, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.RemoveMemberFromGroup(_access, _caller, Examples.Acme, Examples.Engineers, Examples.Grace);

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_that_the_member_is_removed() => Recorded[0].ShouldEqual(new MemberRemovedFromGroup(Examples.Acme, Examples.Engineers, Examples.Grace, Examples.Monday, _caller.Decider));
}

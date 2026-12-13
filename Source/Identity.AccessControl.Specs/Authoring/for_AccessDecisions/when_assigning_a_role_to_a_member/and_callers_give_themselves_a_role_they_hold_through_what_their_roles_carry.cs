// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_callers_give_themselves_a_role_they_hold_through_what_their_roles_carry : given.an_access_administrator
{
    void Establish()
    {
        Seed(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Owner, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Ada, Examples.Viewer);

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_that_the_role_is_assigned() => Recorded[0].ShouldEqual(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Viewer, Examples.Monday, _caller.Decider));
}

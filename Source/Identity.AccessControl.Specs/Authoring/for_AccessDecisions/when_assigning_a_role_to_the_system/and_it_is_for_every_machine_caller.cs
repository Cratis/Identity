// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_the_system;

public class and_it_is_for_every_machine_caller : given.an_access_administrator
{
    void Establish()
    {
        AsOperator();
    }

    void Because() => _result = AccessDecisions.AssignRoleToSystem(_access, _caller, ClientId.NotSet, Examples.Viewer);

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_that_the_role_is_assigned_at_the_system_level() => Recorded[0].ShouldEqual(new RoleAssignedToSystem(ClientId.NotSet, Examples.Viewer, Examples.Monday, _caller.Decider));
}

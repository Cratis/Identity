// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_the_product_has_not_declared_yet : given.an_access_administrator
{
    void Establish()
    {
        _access = _access with { Environment = string.Empty, DeclaredRoles = [] };
    }

    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Grace, "Ghost");

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_that_the_role_is_assigned() => Recorded[0].ShouldEqual(new RoleAssignedToMember(Examples.Acme, Examples.Grace, "Ghost", Examples.Monday, _caller.Decider));
}

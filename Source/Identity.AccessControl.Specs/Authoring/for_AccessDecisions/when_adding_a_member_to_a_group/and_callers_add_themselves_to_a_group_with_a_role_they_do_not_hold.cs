// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_adding_a_member_to_a_group;

public class and_callers_add_themselves_to_a_group_with_a_role_they_do_not_hold : given.an_access_administrator
{
    void Establish()
    {
        Seed(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday.AddDays(-1), Examples.Operator), new RoleAssignedToGroup(Examples.Acme, Examples.Engineers, Examples.Maintainer, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.AddMemberToGroup(_access, _caller, Examples.Acme, Examples.Engineers, Examples.Ada);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_they_can_not_add_themselves() => Refusal.ShouldContain("can not add yourself");
}

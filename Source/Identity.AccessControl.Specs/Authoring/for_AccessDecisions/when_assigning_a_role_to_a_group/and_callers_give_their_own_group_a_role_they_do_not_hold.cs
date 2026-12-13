// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_group;

public class and_callers_give_their_own_group_a_role_they_do_not_hold : given.an_access_administrator
{
    void Establish()
    {
        Seed(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday.AddDays(-1), Examples.Operator), new MemberAddedToGroup(Examples.Acme, Examples.Engineers, Examples.Ada, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.AssignRoleToGroup(_access, _caller, Examples.Acme, Examples.Engineers, Examples.Maintainer);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_they_can_not_give_their_group_the_role() => Refusal.ShouldContain("can not give a group you are in");
}

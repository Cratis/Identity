// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_callers_give_themselves_a_role_they_do_not_hold : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Ada, Examples.Maintainer);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_they_can_not_give_themselves_the_role() => Refusal.ShouldContain("can not give yourself a role");
}

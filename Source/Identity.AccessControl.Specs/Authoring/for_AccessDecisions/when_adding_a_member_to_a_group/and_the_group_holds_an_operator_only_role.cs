// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_adding_a_member_to_a_group;

public class and_the_group_holds_an_operator_only_role : given.an_access_administrator
{
    void Establish()
    {
        Seed(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday.AddDays(-1), Examples.Operator), new RoleAssignedToGroup(Examples.Acme, Examples.Engineers, Examples.Billing, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.AddMemberToGroup(_access, _caller, Examples.Acme, Examples.Engineers, Examples.Grace);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_only_the_operator_adds_to_it() => Refusal.ShouldContain("only the operator assigns");
}

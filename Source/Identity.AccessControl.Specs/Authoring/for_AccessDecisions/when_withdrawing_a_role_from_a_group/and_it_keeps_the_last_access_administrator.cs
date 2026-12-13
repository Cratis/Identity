// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_withdrawing_a_role_from_a_group;

public class and_it_keeps_the_last_access_administrator : given.an_access_administrator
{
    void Establish()
    {
        Seed(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday.AddDays(-1), Examples.Operator), new MemberAddedToGroup(Examples.Acme, Examples.Engineers, Examples.Ada, Examples.Monday.AddDays(-1), Examples.Operator), new RoleAssignedToGroup(Examples.Acme, Examples.Engineers, Examples.Administrator, Examples.Monday.AddDays(-1), Examples.Operator), new RoleWithdrawnFromMember(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.WithdrawRoleFromGroup(_access, _caller, Examples.Acme, Examples.Engineers, Examples.Administrator);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_the_tenant_would_have_no_access_administrator() => Refusal.ShouldContain("without an access administrator");
}

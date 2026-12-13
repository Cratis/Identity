// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_withdrawing_a_role_from_a_member;

public class and_another_access_administrator_remains : given.an_access_administrator
{
    void Establish()
    {
        Seed(new RoleAssignedToMember(Examples.Acme, Examples.Grace, Examples.Owner, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.WithdrawRoleFromMember(_access, _caller, Examples.Acme, Examples.Ada, Examples.Administrator);

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_that_the_role_is_withdrawn() => Recorded[0].ShouldEqual(new RoleWithdrawnFromMember(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday, _caller.Decider));
}

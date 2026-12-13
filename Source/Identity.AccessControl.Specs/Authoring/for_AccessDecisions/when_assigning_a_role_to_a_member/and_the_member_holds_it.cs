// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_the_member_holds_it : given.an_access_administrator
{
    void Establish()
    {
        Seed(new RoleAssignedToMember(Examples.Acme, Examples.Grace, Examples.Maintainer, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Grace, Examples.Maintainer);

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();

    [Fact] void should_not_refuse() => IsRefused.ShouldBeFalse();
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_the_system;

public class and_the_client_holds_it : given.an_access_administrator
{
    void Establish()
    {
        AsOperator();
        Seed(new RoleAssignedToSystem(Examples.Ci, Examples.Maintainer, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.AssignRoleToSystem(_access, _caller, Examples.Ci, Examples.Maintainer);

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();

    [Fact] void should_not_refuse() => IsRefused.ShouldBeFalse();
}

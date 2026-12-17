// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_the_system;

public class and_the_role_is_for_the_system_owner : given.an_access_administrator
{
    void Establish()
    {
        _access = _access.Declaring(new AccessControlDeclared("Production", Examples.DeclaredWithSupport, [])) with { OwnerTenant = Examples.Acme };
        AsOperator();
    }

    void Because() => _result = AccessDecisions.AssignRoleToSystem(_access, _caller, Examples.Ci, Examples.Support);

    [Fact] void should_refuse_it_for_machine_callers() => IsRefused.ShouldBeTrue();

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();
}

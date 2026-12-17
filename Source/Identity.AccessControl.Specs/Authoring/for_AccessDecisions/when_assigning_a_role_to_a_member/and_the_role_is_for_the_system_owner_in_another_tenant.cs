// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_the_role_is_for_the_system_owner_in_another_tenant : given.an_access_administrator
{
    void Establish()
    {
        _access = _access.Declaring(new AccessControlDeclared("Production", Examples.DeclaredWithSupport, [])) with { OwnerTenant = Examples.Globex };
        AsOperator();
    }

    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Grace, Examples.Support);

    [Fact] void should_refuse_even_the_operator() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_it_is_for_the_system_owner() => Refusal.ShouldContain("system owner");

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();
}

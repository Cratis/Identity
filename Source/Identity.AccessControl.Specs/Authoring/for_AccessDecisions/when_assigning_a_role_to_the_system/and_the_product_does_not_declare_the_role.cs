// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_the_system;

public class and_the_product_does_not_declare_the_role : given.an_access_administrator
{
    void Establish()
    {
        AsOperator();
    }

    void Because() => _result = AccessDecisions.AssignRoleToSystem(_access, _caller, Examples.Ci, "Ghost");

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_the_role_is_not_declared() => Refusal.ShouldContain("does not declare the role 'Ghost'");
}

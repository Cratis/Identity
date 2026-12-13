// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_the_role_is_operator_only : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Grace, Examples.Billing);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_only_the_operator_assigns_it() => Refusal.ShouldContain("Only the operator assigns the role 'Billing'");
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_setting_the_product_owner;

public class and_the_system_owner_role_is_assigned_in_the_decided_owner : given.an_access_administrator
{
    void Establish()
    {
        AsOperator();
        Seed(new ProductOwnerSet(Examples.Acme, false, Examples.Monday.AddDays(-1), Examples.Operator));
        _access = _access.WithOwner(null).In("Production") with { Declarations = [new ProductDeclaration("Production", [new DeclaredRole(Examples.Support, "Supports every tenant", [], false) { SystemOwner = true }], [])] };
    }

    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Ada, Examples.Support);

    [Fact] void should_accept_it() => IsRefused.ShouldBeFalse();
}

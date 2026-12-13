// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Holding.for_TenantAccess.when_folding_decisions;

public class and_a_role_is_withdrawn : Specification
{
    IEnumerable<RoleName> _held;

    void Because() => _held = TenantAccess.Of(Examples.Product.Value.ToString("D"), [new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator), new RoleWithdrawnFromMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday.AddMinutes(1), Examples.Operator)]).HeldBy(Examples.Ada);

    [Fact] void should_not_hold_it() => _held.ShouldBeEmpty();
}

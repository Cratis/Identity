// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Holding.for_TenantAccess.when_folding_decisions;

public class and_another_member_holds_a_role : Specification
{
    IEnumerable<RoleName> _held;

    void Because() => _held = TenantAccess.Of(Examples.Product.Value.ToString("D"), [new RoleAssignedToMember(Examples.Acme, Examples.Grace, Examples.Maintainer, Examples.Monday, Examples.Operator)]).HeldBy(Examples.Ada);

    [Fact] void should_not_hold_it() => _held.ShouldBeEmpty();
}

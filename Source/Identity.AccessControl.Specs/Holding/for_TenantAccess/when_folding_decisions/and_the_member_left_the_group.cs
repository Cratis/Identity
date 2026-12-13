// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Holding.for_TenantAccess.when_folding_decisions;

public class and_the_member_left_the_group : Specification
{
    IEnumerable<RoleName> _held;

    void Because() => _held = TenantAccess.Of(Examples.Product.Value.ToString("D"), [new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday, Examples.Operator), new MemberAddedToGroup(Examples.Acme, Examples.Engineers, Examples.Ada, Examples.Monday, Examples.Operator), new RoleAssignedToGroup(Examples.Acme, Examples.Engineers, Examples.Viewer, Examples.Monday, Examples.Operator), new MemberRemovedFromGroup(Examples.Acme, Examples.Engineers, Examples.Ada, Examples.Monday.AddMinutes(1), Examples.Operator)]).HeldBy(Examples.Ada);

    [Fact] void should_not_hold_its_roles() => _held.ShouldBeEmpty();
}

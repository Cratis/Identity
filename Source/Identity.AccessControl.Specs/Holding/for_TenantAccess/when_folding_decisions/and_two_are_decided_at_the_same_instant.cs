// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Holding.for_TenantAccess.when_folding_decisions;

public class and_two_are_decided_at_the_same_instant : Specification
{
    IEnumerable<RoleName> _held;

    void Because() => _held = TenantAccess.Of(Examples.Product.Value.ToString("D"), [new RoleWithdrawnFromMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator), new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator)]).HeldBy(Examples.Ada);

    [Fact] void should_take_the_one_recorded_last() => _held.ShouldContainOnly(Examples.Maintainer);
}

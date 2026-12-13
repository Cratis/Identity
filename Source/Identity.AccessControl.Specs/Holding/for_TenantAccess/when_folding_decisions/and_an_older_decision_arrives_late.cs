// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Holding.for_TenantAccess.when_folding_decisions;

public class and_an_older_decision_arrives_late : Specification
{
    IEnumerable<RoleName> _held;

    void Because() => _held = TenantAccess.Of(Examples.Product.Value.ToString("D"), [new RoleWithdrawnFromMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday.AddMinutes(1), Examples.Operator), new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator)]).HeldBy(Examples.Ada);

    [Fact] void should_keep_the_newest() => _held.ShouldBeEmpty();
}

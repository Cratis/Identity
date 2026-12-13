// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Holding.for_MachineAccess;

public class when_folding_decisions : Specification
{
    MachineAccess _access;

    void Because() => _access = MachineAccess.Of(
        Examples.Product.Value.ToString("D"),
        [
            new RoleAssignedToSystem(ClientId.NotSet, Examples.Viewer, Examples.Monday, Examples.Operator),
            new RoleAssignedToSystem(Examples.Ci, Examples.Maintainer, Examples.Monday, Examples.Operator),
            new RoleAssignedToSystem("other", Examples.Owner, Examples.Monday, Examples.Operator),
            new RoleAssignedToSystem(string.Empty, Examples.Billing, Examples.Monday, Examples.Operator),
            new RoleWithdrawnFromSystem(ClientId.NotSet, Examples.Billing, Examples.Monday.AddMinutes(1), Examples.Operator)
        ]);

    [Fact] void should_give_a_named_client_the_system_roles_and_its_own() => _access.HeldBy(Examples.Ci).ShouldContainOnly(Examples.Viewer, Examples.Maintainer);

    [Fact] void should_give_another_client_only_the_system_roles_and_its_own() => _access.HeldBy("unknown").ShouldContainOnly(Examples.Viewer);

    [Fact] void should_treat_an_empty_client_as_the_system_level() => _access.HeldBy("unknown").ShouldNotContain(Examples.Billing);
}

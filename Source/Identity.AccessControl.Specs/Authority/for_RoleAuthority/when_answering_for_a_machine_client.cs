// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;
using Cratis.Identity.AccessControl.Holding;

namespace Cratis.Identity.AccessControl.Authority.for_RoleAuthority;

public class when_answering_for_a_machine_client : Specification
{
    readonly AccessControlProductOptions _product = new() { Product = Examples.Product.Value, EventStore = "Product" };
    IAccessControlRecords _records;
    IReadOnlyList<RoleName> _roles;

    void Establish()
    {
        var product = Examples.Product.Value.ToString("D");
        _records = Substitute.For<IAccessControlRecords>();
        _records.Ownership(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(call => new ProductOwnership(call.Arg<AccessControlProductOptions>().Owner() ?? TenantId.NotSet, call.Arg<AccessControlProductOptions>().OwnerMembersMayEnterAnyTenant));
        _records.Tenant(_product, Arg.Any<TenantId>(), Arg.Any<CancellationToken>()).Returns(TenantAccess.Empty(product));
        _records.Machines(_product, Arg.Any<CancellationToken>()).Returns(MachineAccess.Of(product,
        [
            new RoleAssignedToSystem(ClientId.NotSet, Examples.Viewer, Examples.Monday, Examples.Operator),
            new RoleAssignedToSystem(Examples.Ci, Examples.Owner, Examples.Monday, Examples.Operator),
            new RoleAssignedToSystem(Examples.Ci, "Ghost", Examples.Monday, Examples.Operator)
        ]));
        _records.DeclaredRoles(_product, Arg.Any<CancellationToken>()).Returns(Examples.Declared);
    }

    async Task Because() => _roles = await new RoleAuthority(_records).RolesFor(_product, new AccessCaller(new(string.Empty, Examples.Ci.Value), TenantId.NotSet, Examples.Ci));

    [Fact]
    void should_give_the_system_roles_the_client_roles_and_what_they_carry_but_not_undeclared_ones() =>
        _roles.ShouldContainOnly(Examples.Viewer, Examples.Owner, Examples.Maintainer, Examples.Administrator);
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;
using Cratis.Identity.AccessControl.Holding;

namespace Cratis.Identity.AccessControl.Authority.for_RoleAuthority;

public class when_the_operator_decided_the_owner : Specification
{
    readonly AccessControlProductOptions _configuredForGlobex = new() { Product = Examples.Product.Value, EventStore = "Product", OwnerTenant = "globex" };
    IAccessControlRecords _records;
    IReadOnlyList<RoleName> _adaInGlobex;

    void Establish()
    {
        var product = Examples.Product.Value.ToString("D");
        _records = Substitute.For<IAccessControlRecords>();

        // The operator decided that Acme owns the product, whatever the host is configured with.
        _records.Ownership(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(new ProductOwnership(Examples.Acme, true));
        _records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Acme, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product, [new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Support, Examples.Monday, Examples.Operator)]));
        _records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Globex, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product, [new RoleAssignedToMember(Examples.Globex, Examples.Ada, Examples.Viewer, Examples.Monday, Examples.Operator)]));
        _records.Machines(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(MachineAccess.Empty(product));
        _records.DeclaredRoles(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(Examples.DeclaredWithSupport);
    }

    async Task Because() => _adaInGlobex = await new RoleAuthority(_records).RolesFor(_configuredForGlobex, new AccessCaller(Examples.Ada, Examples.Globex, ClientId.NotSet));

    [Fact] void should_carry_the_system_owner_roles_of_the_decided_owner_into_every_tenant() => _adaInGlobex.ShouldContainOnly(Examples.Viewer, Examples.Support);
}

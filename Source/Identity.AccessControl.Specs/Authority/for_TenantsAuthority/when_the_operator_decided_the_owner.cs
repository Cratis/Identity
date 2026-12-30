// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;
using Cratis.Identity.AccessControl.Holding;

namespace Cratis.Identity.AccessControl.Authority.for_TenantsAuthority;

public class when_the_operator_decided_the_owner : Specification
{
    readonly AccessControlProductOptions _configuredClosed = new() { Product = Examples.Product.Value, EventStore = "Product", OwnerTenant = "acme" };
    IReadOnlyList<SelectableTenant> _tenants;

    async Task Because()
    {
        var product = Examples.Product.Value.ToString("D");
        var records = Substitute.For<IAccessControlRecords>();

        // The host is configured so the owner's people may not enter any tenant; the operator decided that they may.
        records.Ownership(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(new ProductOwnership(Examples.Acme, true));
        records.Tenants(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns([Examples.Acme, Examples.Globex]);
        records.DeclaredRoles(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(Examples.DeclaredWithSupport);
        records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Acme, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product, [new RoleAssignedToMember(Examples.Acme, Examples.Linus, Examples.Support, Examples.Monday, Examples.Operator)]));
        records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Globex, Arg.Any<CancellationToken>()).Returns(TenantAccess.Empty(product));
        _tenants = await new TenantsAuthority(records).TenantsFor(_configuredClosed, Examples.Linus);
    }

    [Fact] void should_let_the_owners_people_enter_every_tenant() => _tenants.Select(tenant => tenant.Id).ShouldContainOnly("acme", "globex");
}

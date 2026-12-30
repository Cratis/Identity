// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;
using Cratis.Identity.AccessControl.Holding;

namespace Cratis.Identity.AccessControl.Authority.for_RoleAuthority;

public class when_answering_for_a_person_of_the_owner_tenant : Specification
{
    readonly AccessControlProductOptions _product = new() { Product = Examples.Product.Value, EventStore = "Product", OwnerTenant = "acme" };
    IAccessControlRecords _records;
    IReadOnlyList<RoleName> _adaInGlobex;
    IReadOnlyList<RoleName> _graceInGlobex;
    IReadOnlyList<RoleName> _adaInAcme;
    IReadOnlyList<RoleName> _adaWithoutTenant;
    IReadOnlyList<RoleName> _adaWithoutAnOwnerTenant;

    void Establish()
    {
        var product = Examples.Product.Value.ToString("D");
        _records = Substitute.For<IAccessControlRecords>();
        _records.Ownership(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(call => new ProductOwnership(call.Arg<AccessControlProductOptions>().Owner() ?? TenantId.NotSet, call.Arg<AccessControlProductOptions>().OwnerMembersMayEnterAnyTenant));

        // Ada is a system owner person: Support, and Maintainer for her own work, in the owner tenant, Acme.
        _records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Acme, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product,
            [
                new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator),
                new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Support, Examples.Monday, Examples.Operator)
            ]));

        // Globex holds Viewer for both, and a Support role for Grace that should never have been assigned there.
        _records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Globex, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product,
            [
                new RoleAssignedToMember(Examples.Globex, Examples.Ada, Examples.Viewer, Examples.Monday, Examples.Operator),
                new RoleAssignedToMember(Examples.Globex, Examples.Grace, Examples.Viewer, Examples.Monday, Examples.Operator),
                new RoleAssignedToMember(Examples.Globex, Examples.Grace, Examples.Support, Examples.Monday, Examples.Operator)
            ]));
        _records.Machines(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(MachineAccess.Empty(product));
        _records.DeclaredRoles(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(Examples.DeclaredWithSupport);
    }

    async Task Because()
    {
        var authority = new RoleAuthority(_records);
        _adaInGlobex = await authority.RolesFor(_product, new AccessCaller(Examples.Ada, Examples.Globex, ClientId.NotSet));
        _graceInGlobex = await authority.RolesFor(_product, new AccessCaller(Examples.Grace, Examples.Globex, ClientId.NotSet));
        _adaInAcme = await authority.RolesFor(_product, new AccessCaller(Examples.Ada, Examples.Acme, ClientId.NotSet));
        _adaWithoutTenant = await authority.RolesFor(_product, new AccessCaller(Examples.Ada, TenantId.NotSet, ClientId.NotSet));
        _adaWithoutAnOwnerTenant = await authority.RolesFor(
            new AccessControlProductOptions { Product = Examples.Product.Value, EventStore = "Product" },
            new AccessCaller(Examples.Ada, Examples.Acme, ClientId.NotSet));
    }

    [Fact] void should_union_what_is_held_in_the_tenant_with_the_system_owner_roles_held_in_the_owner_tenant() => _adaInGlobex.ShouldContainOnly(Examples.Viewer, Examples.Support);
    [Fact] void should_keep_the_other_roles_of_the_owner_tenant_in_the_owner_tenant() => _adaInGlobex.ShouldNotContain(Examples.Maintainer);
    [Fact] void should_give_every_role_held_in_the_owner_tenant_in_the_owner_tenant() => _adaInAcme.ShouldContain(Examples.Maintainer, Examples.Support, Examples.Viewer);
    [Fact] void should_ignore_a_system_owner_role_held_in_another_tenant() => _graceInGlobex.ShouldContainOnly(Examples.Viewer);
    [Fact] void should_carry_the_system_owner_roles_into_a_request_that_names_no_tenant() => _adaWithoutTenant.ShouldContainOnly(Examples.Support);
    [Fact] void should_ignore_a_system_owner_role_when_the_product_has_no_owner_tenant() => _adaWithoutAnOwnerTenant.ShouldNotContain(Examples.Support);
}

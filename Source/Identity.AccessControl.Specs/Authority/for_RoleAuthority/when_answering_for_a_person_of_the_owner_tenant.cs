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
    IReadOnlyList<RoleName> _inGlobex;
    IReadOnlyList<RoleName> _inGlobexAsGrace;
    IReadOnlyList<RoleName> _withoutTenant;

    void Establish()
    {
        var product = Examples.Product.Value.ToString("D");
        _records = Substitute.For<IAccessControlRecords>();
        _records.Tenant(_product, Examples.Acme, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product, [new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator)]));
        _records.Tenant(_product, Examples.Globex, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product,
            [
                new RoleAssignedToMember(Examples.Globex, Examples.Ada, Examples.Viewer, Examples.Monday, Examples.Operator),
                new RoleAssignedToMember(Examples.Globex, Examples.Grace, Examples.Viewer, Examples.Monday, Examples.Operator)
            ]));
        _records.Machines(_product, Arg.Any<CancellationToken>()).Returns(MachineAccess.Empty(product));
        _records.DeclaredRoles(_product, Arg.Any<CancellationToken>()).Returns(Examples.Declared);
    }

    async Task Because()
    {
        var authority = new RoleAuthority(_records);
        _inGlobex = await authority.RolesFor(_product, new AccessCaller(Examples.Ada, Examples.Globex, ClientId.NotSet));
        _inGlobexAsGrace = await authority.RolesFor(_product, new AccessCaller(Examples.Grace, Examples.Globex, ClientId.NotSet));
        _withoutTenant = await authority.RolesFor(_product, new AccessCaller(Examples.Ada, TenantId.NotSet, ClientId.NotSet));
    }

    [Fact] void should_union_what_is_held_in_the_tenant_with_what_is_held_in_the_owner_tenant() => _inGlobex.ShouldContain(Examples.Viewer, Examples.Maintainer);
    [Fact] void should_carry_nothing_for_a_person_who_holds_nothing_in_the_owner_tenant() => _inGlobexAsGrace.ShouldContainOnly(Examples.Viewer);
    [Fact] void should_carry_the_owner_roles_into_a_request_that_names_no_tenant() => _withoutTenant.ShouldContain(Examples.Maintainer);
}

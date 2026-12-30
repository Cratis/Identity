// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;
using Cratis.Identity.AccessControl.Holding;

namespace Cratis.Identity.AccessControl.Authority.for_TenantsAuthority;

public class when_listing_the_tenants_of_a_person : Specification
{
    readonly AccessControlProductOptions _closed = new() { Product = Examples.Product.Value, EventStore = "Product", OwnerTenant = "acme" };
    readonly AccessControlProductOptions _open = new() { Product = Examples.Product.Value, EventStore = "Product", OwnerTenant = "acme", OwnerMembersMayEnterAnyTenant = true };
    readonly Member _hopper = new("github", "hopper");
    readonly Member _stranger = new("github", "stranger");
    IAccessControlRecords _records;
    IReadOnlyList<SelectableTenant> _guest;
    IReadOnlyList<SelectableTenant> _ownerClosed;
    IReadOnlyList<SelectableTenant> _ownerOpen;
    IReadOnlyList<SelectableTenant> _systemOwner;
    IReadOnlyList<SelectableTenant> _systemOwnerThroughGroup;
    IReadOnlyList<SelectableTenant> _nobody;

    void Establish()
    {
        var product = Examples.Product.Value.ToString("D");
        _records = Substitute.For<IAccessControlRecords>();
        _records.Ownership(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(call => new ProductOwnership(call.Arg<AccessControlProductOptions>().Owner() ?? TenantId.NotSet, call.Arg<AccessControlProductOptions>().OwnerMembersMayEnterAnyTenant));
        _records.Tenants(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns([Examples.Acme, Examples.Globex]);
        _records.DeclaredRoles(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(Examples.DeclaredWithSupport);
        _records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Acme, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product,
            [
                new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator),
                new RoleAssignedToMember(Examples.Acme, Examples.Linus, Examples.Support, Examples.Monday, Examples.Operator),
                new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday, Examples.Operator),
                new RoleAssignedToGroup(Examples.Acme, Examples.Engineers, Examples.Support, Examples.Monday, Examples.Operator),
                new MemberAddedToGroup(Examples.Acme, Examples.Engineers, _hopper, Examples.Monday, Examples.Operator)
            ]));
        _records.Tenant(Arg.Any<AccessControlProductOptions>(), Examples.Globex, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            product, [new RoleAssignedToMember(Examples.Globex, Examples.Grace, Examples.Viewer, Examples.Monday, Examples.Operator)]));
    }

    async Task Because()
    {
        var authority = new TenantsAuthority(_records);
        _guest = await authority.TenantsFor(_closed, Examples.Grace);
        _ownerClosed = await authority.TenantsFor(_closed, Examples.Linus);
        _ownerOpen = await authority.TenantsFor(_open, Examples.Ada);
        _systemOwner = await authority.TenantsFor(_open, Examples.Linus);
        _systemOwnerThroughGroup = await authority.TenantsFor(_open, _hopper);
        _nobody = await authority.TenantsFor(_open, _stranger);
    }

    [Fact] void should_list_the_tenant_a_person_was_given_a_place_in() => _guest.Select(tenant => tenant.Id).ShouldContainOnly("globex");
    [Fact] void should_list_only_the_owner_tenant_when_the_owners_people_may_not_enter_any_tenant() => _ownerClosed.Select(tenant => tenant.Id).ShouldContainOnly("acme");
    [Fact] void should_list_only_the_owner_tenant_to_a_person_holding_no_system_owner_role_there() => _ownerOpen.Select(tenant => tenant.Id).ShouldContainOnly("acme");
    [Fact] void should_list_every_tenant_to_a_system_owner_when_the_owners_people_may_enter_any() => _systemOwner.Select(tenant => tenant.Id).ShouldContainOnly("acme", "globex");
    [Fact] void should_list_every_tenant_to_a_system_owner_through_a_group() => _systemOwnerThroughGroup.Select(tenant => tenant.Id).ShouldContainOnly("acme", "globex");
    [Fact] void should_read_a_tenant_by_its_words_capitalized() => TenantsAuthority.NameOf("fjordkraft-smakraft-as").ShouldEqual("Fjordkraft Smakraft As");
    [Fact] void should_name_the_tenant_a_person_may_enter() => _guest.Single().Name.ShouldEqual("Globex");
    [Fact] void should_list_nothing_to_a_person_without_a_place_anywhere() => _nobody.ShouldBeEmpty();
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Realm.for_IdentityRealmNamespaces;

public class when_deciding_what_belongs_to_the_realm : Specification
{
    [Theory]
    [InlineData("Cratis.Identity.Clients.Registering", true)]
    [InlineData("Cratis.Identity.AccessControlled", true)]
    [InlineData("Cratis.Identity.AccessControl", false)]
    [InlineData("Cratis.Identity.AccessControl.Authoring.Members", false)]
    [InlineData("Cratis.Identity.AccessControl.Authoring.Members.TenantMember.MembersOf", false)]
    [InlineData("Example.Other", false)]
    [InlineData(null, false)]
    public void should_pin_every_identity_operation_but_access_control(string? name, bool realm) => IdentityRealmNamespaces.IsRealm(name).ShouldEqual(realm);
}

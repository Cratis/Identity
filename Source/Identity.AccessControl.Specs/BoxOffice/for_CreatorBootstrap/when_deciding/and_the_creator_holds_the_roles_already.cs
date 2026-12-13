// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.BoxOffice.for_CreatorBootstrap.when_deciding;

public class and_the_creator_holds_the_roles_already : given.a_registered_tenant
{
    void Establish() => _access = _access.Apply(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator)).Apply(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday, Examples.Operator));

    void Because() => _recorded = [.. CreatorBootstrap.Decide(_access, Registered("Maintainer"), Examples.Monday)];

    [Fact] void should_assign_nothing() => Decisions.ShouldBeEmpty();
}

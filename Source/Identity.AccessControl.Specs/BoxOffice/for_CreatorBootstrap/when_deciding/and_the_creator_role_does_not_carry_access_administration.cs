// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.BoxOffice.for_CreatorBootstrap.when_deciding;

public class and_the_creator_role_does_not_carry_access_administration : given.a_registered_tenant
{
    void Because() => _recorded = [.. CreatorBootstrap.Decide(_access, Registered("Maintainer"), Examples.Monday)];

    [Fact] void should_assign_the_creator_role_and_access_administration() => Decisions.ShouldContainOnly(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, CreatorBootstrap.Decider), new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday, CreatorBootstrap.Decider));
}

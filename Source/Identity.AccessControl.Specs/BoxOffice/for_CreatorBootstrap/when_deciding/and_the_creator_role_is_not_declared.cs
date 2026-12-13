// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.BoxOffice.for_CreatorBootstrap.when_deciding;

public class and_the_creator_role_is_not_declared : given.a_registered_tenant
{
    void Because() => _recorded = [.. CreatorBootstrap.Decide(_access, Registered("Ghost"), Examples.Monday)];

    [Fact] void should_only_assign_access_administration() => Decisions.ShouldContainOnly(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday, CreatorBootstrap.Decider));
}

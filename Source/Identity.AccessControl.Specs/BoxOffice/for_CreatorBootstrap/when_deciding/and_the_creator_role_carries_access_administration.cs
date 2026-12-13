// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.BoxOffice.for_CreatorBootstrap.when_deciding;

public class and_the_creator_role_carries_access_administration : given.a_registered_tenant
{
    void Because() => _recorded = [.. CreatorBootstrap.Decide(_access, Registered("Owner"), Examples.Monday)];

    [Fact] void should_only_assign_the_creator_role() => Decisions.ShouldContainOnly(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Owner, Examples.Monday, CreatorBootstrap.Decider));
}

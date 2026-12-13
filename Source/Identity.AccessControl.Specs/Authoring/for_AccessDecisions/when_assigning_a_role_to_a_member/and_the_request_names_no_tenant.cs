// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_assigning_a_role_to_a_member;

public class and_the_request_names_no_tenant : given.an_access_administrator
{
    void Establish()
    {
        _caller = _caller with { RequestTenant = TenantId.NotSet };
    }

    void Because() => _result = AccessDecisions.AssignRoleToMember(_access, _caller, Examples.Acme, Examples.Grace, Examples.Maintainer);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_access_is_managed_in_the_signed_in_tenant() => Refusal.ShouldContain("tenant you are signed in to");
}

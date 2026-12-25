// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_removing_a_member_from_a_tenant;

public class and_the_member_is_the_last_access_administrator : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.RemoveMemberFromTenant(_access, _caller, Examples.Acme, Examples.Ada);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();
    [Fact] void should_say_why() => Refusal.ShouldContain("without an access administrator");
}

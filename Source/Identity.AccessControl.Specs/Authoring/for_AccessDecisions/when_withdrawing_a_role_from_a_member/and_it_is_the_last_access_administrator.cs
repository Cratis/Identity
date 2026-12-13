// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_withdrawing_a_role_from_a_member;

public class and_it_is_the_last_access_administrator : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.WithdrawRoleFromMember(_access, _caller, Examples.Acme, Examples.Ada, Examples.Administrator);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_the_tenant_would_have_no_access_administrator() => Refusal.ShouldContain("without an access administrator");
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_withdrawing_a_role_from_a_member;

public class and_the_member_does_not_hold_it : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.WithdrawRoleFromMember(_access, _caller, Examples.Acme, Examples.Grace, Examples.Maintainer);

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();

    [Fact] void should_not_refuse() => IsRefused.ShouldBeFalse();
}

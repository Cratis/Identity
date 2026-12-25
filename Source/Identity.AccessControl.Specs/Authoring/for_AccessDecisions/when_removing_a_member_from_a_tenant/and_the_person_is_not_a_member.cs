// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_removing_a_member_from_a_tenant;

public class and_the_person_is_not_a_member : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.RemoveMemberFromTenant(_access, _caller, Examples.Acme, Examples.Linus);

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();
    [Fact] void should_not_refuse() => IsRefused.ShouldBeFalse();
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_adding_a_member_to_a_group;

public class and_the_group_does_not_exist : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.AddMemberToGroup(_access, _caller, Examples.Acme, Examples.Engineers, Examples.Grace);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_there_is_no_such_group() => Refusal.ShouldContain("no such group");
}

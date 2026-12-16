// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_recording_a_member_profile;

public class and_it_is_held_already : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.RecordMemberProfile(
        _caller,
        Examples.Acme,
        new MemberProfile("Grace Hopper", "grace@example.org"),
        new MemberProfileRecorded(Examples.Grace, "Grace Hopper", "grace@example.org"));

    [Fact] void should_record_nothing() => (_result.TryGetResult(out var facts) && !facts.Any()).ShouldBeTrue();
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_recording_a_member_joined;

public class and_they_are_not_listed : given.an_access_administrator
{
    object[] _facts;

    void Because()
    {
        _result = AccessDecisions.RecordMemberJoined(_access, _caller, Examples.Acme, Examples.Grace);
        _facts = _result.TryGetResult(out var facts) ? [.. facts] : [];
    }

    [Fact] void should_record_that_they_joined() => _facts.ShouldEqual([new MemberJoinedTenantRecorded(Examples.Acme, Examples.Grace)]);
}

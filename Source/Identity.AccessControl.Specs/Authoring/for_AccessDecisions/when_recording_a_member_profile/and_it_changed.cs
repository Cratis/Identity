// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_recording_a_member_profile;

public class and_it_changed : given.an_access_administrator
{
    MemberProfileRecorded _recorded;
    object[] _facts;

    void Establish() => _recorded = new MemberProfileRecorded(Examples.Grace, "Grace Hopper", "grace@example.org");

    void Because()
    {
        _result = AccessDecisions.RecordMemberProfile(_caller, Examples.Acme, new MemberProfile("Grace", "grace@example.org"), _recorded);
        _facts = _result.TryGetResult(out var facts) ? [.. facts] : [];
    }

    [Fact] void should_record_the_profile() => _facts.ShouldEqual([_recorded]);
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_recording_a_member_joined;

public class and_it_is_another_tenant : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.RecordMemberJoined(_access, _caller, Examples.Globex, Examples.Grace);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();
}

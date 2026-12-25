// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Ante.for_AcceptedInvitation.when_deciding;

public class and_the_person_is_listed_with_the_roles_already : given.an_accepted_invitation
{
    void Because()
    {
        foreach (var fact in AcceptedInvitation.Decide(_access, null, Examples.Acme.Value, Grace, "Grace Hopper", "grace@example.com", ["Owner"], Examples.Monday))
        {
            _access = AcceptedInvitation.Apply(_access, fact);
        }

        _recorded = [.. AcceptedInvitation.Decide(_access, new MemberProfile(new MemberName("Grace Hopper"), new MemberEmail("grace@example.com")), Examples.Acme.Value, Grace, "Grace Hopper", "grace@example.com", ["Owner"], Examples.Monday)];
    }

    [Fact] void should_record_nothing_more() => _recorded.ShouldBeEmpty();
}

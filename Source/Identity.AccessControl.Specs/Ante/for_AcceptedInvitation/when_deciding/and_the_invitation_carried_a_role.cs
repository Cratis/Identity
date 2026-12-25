// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Ante.for_AcceptedInvitation.when_deciding;

public class and_the_invitation_carried_a_role : given.an_accepted_invitation
{
    void Because() => _recorded = [.. AcceptedInvitation.Decide(_access, null, Examples.Acme.Value, Grace, "Grace Hopper", "grace@example.com", ["Owner"], Examples.Monday)];

    [Fact] void should_list_the_member() => _recorded.OfType<MemberJoinedTenantRecorded>().Count().ShouldEqual(1);

    [Fact] void should_record_their_name_and_address() => _recorded.OfType<MemberProfileRecorded>().Single().ShouldMatch(profile => profile.Name.Value == "Grace Hopper" && profile.Email.Value == "grace@example.com");

    [Fact] void should_give_the_role() => Decisions.ShouldContain(new RoleAssignedToMember(Examples.Acme, Grace, Examples.Owner, Examples.Monday, AcceptedInvitation.Decider));
}

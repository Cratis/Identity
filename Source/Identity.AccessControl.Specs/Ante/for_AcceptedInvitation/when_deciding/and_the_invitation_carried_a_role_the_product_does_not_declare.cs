// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Ante.for_AcceptedInvitation.when_deciding;

public class and_the_invitation_carried_a_role_the_product_does_not_declare : given.an_accepted_invitation
{
    void Because() => _recorded = [.. AcceptedInvitation.Decide(_access, null, Examples.Acme.Value, Grace, string.Empty, string.Empty, ["Nobody"], Examples.Monday)];

    [Fact] void should_still_list_the_member() => _recorded.OfType<MemberJoinedTenantRecorded>().Count().ShouldEqual(1);

    [Fact] void should_leave_the_role_out() => Decisions.OfType<RoleAssignedToMember>().ShouldBeEmpty();

    [Fact] void should_record_no_profile_when_none_was_given() => _recorded.OfType<MemberProfileRecorded>().ShouldBeEmpty();
}

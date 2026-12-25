// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_removing_a_member_from_a_tenant;

public class and_the_member_holds_roles_and_groups : given.an_access_administrator
{
    static readonly GroupId _team = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    ProductAccess _after;

    IEnumerable<object> Facts => _result.TryGetResult(out var facts) ? facts : [];

    void Establish()
    {
        Seed(
            new RoleAssignedToMember(Examples.Acme, Examples.Grace, Examples.Owner, Examples.Monday.AddDays(-1), Examples.Operator),
            new GroupDefined(Examples.Acme, _team, "Team", Examples.Monday.AddDays(-1), Examples.Operator),
            new MemberAddedToGroup(Examples.Acme, _team, Examples.Grace, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because()
    {
        _result = AccessDecisions.RemoveMemberFromTenant(_access, _caller, Examples.Acme, Examples.Grace);
        _after = _access with
        {
            MemberRoles = [.. _access.MemberRoles.Where(held => held.Member != Examples.Grace)],
            GroupMembers = [.. _access.GroupMembers.Where(held => held.Member != Examples.Grace)]
        };
    }

    [Fact] void should_withdraw_the_role() => Recorded.OfType<RoleWithdrawnFromMember>().Single().ShouldEqual(new RoleWithdrawnFromMember(Examples.Acme, Examples.Grace, Examples.Owner, Examples.Monday, _caller.Decider));
    [Fact] void should_take_the_member_out_of_the_group() => Recorded.OfType<MemberRemovedFromGroup>().Single().Member.ShouldEqual(Examples.Grace);
    [Fact] void should_delist_the_member() => Facts.OfType<MemberRemovedFromTenantRecorded>().Single().ShouldEqual(new MemberRemovedFromTenantRecorded(Examples.Acme, Examples.Grace));
    [Fact] void should_leave_the_member_with_no_effective_role() => _after.EffectiveFor(Examples.Acme, Examples.Grace).ShouldBeEmpty();
}

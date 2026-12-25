// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_removing_a_member_from_a_tenant;

public class and_the_member_is_invited_again : given.an_access_administrator
{
    bool _listedAfterRemoval;
    bool _recordedAgain;

    void Establish() => Seed(new RoleAssignedToMember(Examples.Acme, Examples.Grace, Examples.Owner, Examples.Monday.AddDays(-1), Examples.Operator));

    void Because()
    {
        _result = AccessDecisions.RemoveMemberFromTenant(_access, _caller, Examples.Acme, Examples.Grace);
        _result.TryGetResult(out var facts);
        var access = facts.Select(DecisionEvents.PublicOf).OfType<object>().Aggregate(_access, (held, fact) => held.Apply(fact)) with { Members = [] };
        _listedAfterRemoval = access.IsListed(Examples.Acme, Examples.Grace);

        _result = AccessDecisions.RecordMemberJoined(access, _caller, Examples.Acme, Examples.Grace);
        _recordedAgain = _result.TryGetResult(out var joined) && joined.Any();
    }

    [Fact] void should_not_be_listed_after_the_removal() => _listedAfterRemoval.ShouldBeFalse();
    [Fact] void should_be_listed_again_when_they_accept_a_new_invitation() => _recordedAgain.ShouldBeTrue();
}

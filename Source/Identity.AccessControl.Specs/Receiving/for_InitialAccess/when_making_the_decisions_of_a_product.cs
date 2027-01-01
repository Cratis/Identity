// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Receiving.for_InitialAccess;

public class when_making_the_decisions_of_a_product : Specification
{
    IReadOnlyList<(TenantId Tenant, RoleAssignedToMemberReceived Decision, IdempotencyKey Key)> _decisions;

    void Because() => _decisions = InitialAccess.Decisions(
        new AccessControlProductOptions
        {
            Product = Examples.Product.Value,
            InitialAccess =
            [
                new() { Tenant = "cratis", IdentityProvider = "github", Subject = "134365", Role = "Administrator" },
                new() { Tenant = "cratis", IdentityProvider = "github", Subject = " 134365 ", Role = "Administrator" },
                new() { Tenant = "cratis", IdentityProvider = "github", Subject = "13407188", Role = "Administrator" },
                new() { Tenant = "cratis", IdentityProvider = "github", Subject = string.Empty, Role = "Administrator" }
            ]
        });

    [Fact] void should_make_one_for_each_member_and_role() => _decisions.Select(_ => _.Decision.Decision.Member.Subject).ShouldContainOnly("134365", "13407188");

    [Fact] void should_leave_out_an_entry_that_is_not_complete() => _decisions.Count.ShouldEqual(2);

    [Fact] void should_give_every_decision_its_own_key() => _decisions.Select(_ => _.Key.Value).Distinct().Count().ShouldEqual(2);

    [Fact] void should_decide_it_as_cratis_identity() => _decisions.All(_ => _.Decision.Decision.DecidedBy == InitialAccess.Decider).ShouldBeTrue();

    [Fact] void should_decide_it_at_the_same_moment_every_time() => _decisions.All(_ => _.Decision.Decision.DecidedAt == InitialAccess.DecidedAt).ShouldBeTrue();

    [Fact] void should_record_it_in_the_tenant() => _decisions.All(_ => _.Tenant.Value == "cratis").ShouldBeTrue();
}

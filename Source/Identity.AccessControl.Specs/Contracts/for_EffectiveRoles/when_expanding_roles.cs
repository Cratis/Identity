// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Contracts.for_EffectiveRoles;

public class when_expanding_roles : Specification
{
    [Fact]
    void should_add_what_a_role_carries_transitively() =>
        EffectiveRoles.Of([Examples.Owner], Examples.Declared).ShouldContainOnly(Examples.Owner, Examples.Maintainer, Examples.Viewer, Examples.Administrator);

    [Fact]
    void should_leave_out_a_role_that_is_not_declared() =>
        EffectiveRoles.Of([Examples.Viewer, "Ghost"], Examples.Declared).ShouldContainOnly(Examples.Viewer);

    [Fact]
    void should_keep_cratis_identitys_own_roles_without_a_declaration() =>
        EffectiveRoles.Of([Examples.Reader], []).ShouldContainOnly(Examples.Reader);

    [Fact]
    void should_not_follow_what_an_undeclared_role_carries() =>
        EffectiveRoles.Of(["Ghost"], [new DeclaredRole("Other", string.Empty, [Examples.Viewer], false), new DeclaredRole(Examples.Viewer, string.Empty, [], false)]).ShouldBeEmpty();

    [Fact]
    void should_follow_a_cycle_once()
    {
        DeclaredRole[] cyclic = [new("A", string.Empty, ["B"], false), new("B", string.Empty, ["A", "C"], false), new("C", string.Empty, [], false)];
        EffectiveRoles.Of(["A"], cyclic).Select(role => role.Value).ShouldContainOnly("A", "B", "C");
    }

    [Fact]
    void should_compare_names_case_sensitively() =>
        EffectiveRoles.Of(["maintainer"], Examples.Declared).ShouldBeEmpty();
}

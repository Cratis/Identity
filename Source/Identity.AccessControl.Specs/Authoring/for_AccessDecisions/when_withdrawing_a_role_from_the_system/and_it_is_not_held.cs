// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_withdrawing_a_role_from_the_system;

public class and_it_is_not_held : given.an_access_administrator
{
    void Establish()
    {
        AsOperator();
    }

    void Because() => _result = AccessDecisions.WithdrawRoleFromSystem(_access, _caller, Examples.Ci, Examples.Viewer);

    [Fact] void should_record_nothing() => Recorded.ShouldBeEmpty();

    [Fact] void should_not_refuse() => IsRefused.ShouldBeFalse();
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_defining_a_group;

public class and_it_exists_with_another_name : given.an_access_administrator
{
    void Establish()
    {
        Seed(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday.AddDays(-1), Examples.Operator));
    }

    void Because() => _result = AccessDecisions.DefineGroup(_access, _caller, Examples.Acme, Examples.Engineers, "Builders");

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();

    [Fact] void should_say_the_group_exists() => Refusal.ShouldContain("already exists");
}

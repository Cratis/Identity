// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_defining_a_group;

public class and_it_does_not_exist : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.DefineGroup(_access, _caller, Examples.Acme, Examples.Engineers, "Engineers");

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_that_the_group_is_defined() => Recorded[0].ShouldEqual(new GroupDefined(Examples.Acme, Examples.Engineers, "Engineers", Examples.Monday, _caller.Decider));
}

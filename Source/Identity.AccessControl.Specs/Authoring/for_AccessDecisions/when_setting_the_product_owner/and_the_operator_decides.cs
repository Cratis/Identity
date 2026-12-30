// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_setting_the_product_owner;

public class and_the_operator_decides : given.an_access_administrator
{
    void Establish() => AsOperator();

    void Because() => _result = AccessDecisions.SetProductOwner(_access, _caller, Examples.Acme, true);

    [Fact] void should_record_one_fact() => Recorded.Count.ShouldEqual(1);

    [Fact] void should_record_the_owner_and_that_its_people_may_enter_every_tenant() => Recorded[0].ShouldEqual(new ProductOwnerSet(Examples.Acme, true, Examples.Monday, _caller.Decider));
}

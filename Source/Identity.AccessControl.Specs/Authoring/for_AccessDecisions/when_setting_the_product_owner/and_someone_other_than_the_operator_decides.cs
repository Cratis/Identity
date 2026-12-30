// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_setting_the_product_owner;

public class and_someone_other_than_the_operator_decides : given.an_access_administrator
{
    void Because() => _result = AccessDecisions.SetProductOwner(_access, _caller, Examples.Acme, true);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();
}

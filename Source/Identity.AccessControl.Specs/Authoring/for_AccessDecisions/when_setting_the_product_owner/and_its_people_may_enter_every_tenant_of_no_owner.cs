// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.when_setting_the_product_owner;

public class and_its_people_may_enter_every_tenant_of_no_owner : given.an_access_administrator
{
    void Establish() => AsOperator();

    void Because() => _result = AccessDecisions.SetProductOwner(_access, _caller, TenantId.NotSet, true);

    [Fact] void should_refuse() => IsRefused.ShouldBeTrue();
}

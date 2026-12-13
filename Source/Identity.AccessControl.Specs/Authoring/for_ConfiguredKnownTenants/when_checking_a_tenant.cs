// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Tenancy;
using Cratis.Identity.AccessControl.given;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Authoring.for_ConfiguredKnownTenants;

public class when_checking_a_tenant : Specification
{
    static readonly Guid _unlisted = Guid.Parse("c2a8e7a1-5a73-4f0e-8a8c-2b1f9a0d6e33");
    ConfiguredKnownTenants _tenants;
    bool _listed;
    bool _unknown;
    bool _anyForUnlisted;

    void Establish()
    {
        var options = Substitute.For<IOptionsMonitor<AccessControlAuthoringOptions>>();
        options.CurrentValue.Returns(new AccessControlAuthoringOptions { Tenants = new Dictionary<Guid, IEnumerable<string>> { [Examples.Product.Value] = ["ACME"] } });
        _tenants = new(options);
    }

    async Task Because()
    {
        _listed = await _tenants.Exists(Examples.Product, Examples.Acme);
        _unknown = await _tenants.Exists(Examples.Product, Examples.Globex);
        _anyForUnlisted = await _tenants.Exists(_unlisted, Examples.Globex);
    }

    [Fact] void should_know_a_configured_tenant_whatever_its_case() => _listed.ShouldBeTrue();

    [Fact] void should_refuse_a_tenant_that_is_not_configured_for_a_product_with_a_list() => _unknown.ShouldBeFalse();

    [Fact] void should_accept_any_named_tenant_of_a_product_without_a_list() => _anyForUnlisted.ShouldBeTrue();
}

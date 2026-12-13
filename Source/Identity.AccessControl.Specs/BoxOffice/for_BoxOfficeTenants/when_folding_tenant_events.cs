// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Identity.AccessControl.given;
using Cratis.Showrunner.BoxOffice.Contracts.People;
using Cratis.Showrunner.BoxOffice.Contracts.Tenants;
using BoxOfficeTenantId = Cratis.Showrunner.BoxOffice.Contracts.TenantId;

namespace Cratis.Identity.AccessControl.BoxOffice.for_BoxOfficeTenants;

public class when_folding_tenant_events : Specification
{
    static readonly Guid _other = Guid.Parse("a3c5bb40-1b8e-4a6c-9f73-0c9f4f0e5d21");
    IReadOnlyDictionary<Guid, IReadOnlySet<TenantId>> _tenants;

    static (object, EventContext) For(Guid? product, object @event) =>
        (@event, EventContext.Empty with { NamedTags = product is { } id ? [new NamedTag(WellKnownTags.Audience, id.ToString("D"))] : [] });

    static TenantRegistered Registered(string tenant) =>
        new(new BoxOfficeTenantId(tenant), new TenantName(tenant), new Person(new("github"), new("ada"), new("Ada"), new("ada@example.com")), new TenantRole("Maintainer"));

    void Because() => _tenants = BoxOfficeTenants.Fold(
    [
        For(Examples.Product.Value, Registered("acme")),
        For(Examples.Product.Value, Registered("globex")),
        For(Examples.Product.Value, new TenantClosing(new BoxOfficeTenantId("globex"))),
        For(_other, new TenantProvisioned(new BoxOfficeTenantId("initech"))),
        For(null, Registered("stray"))
    ]);

    [Fact] void should_know_a_registered_tenant() => _tenants[Examples.Product.Value].ShouldContainOnly(Examples.Acme);

    [Fact] void should_keep_the_tenants_of_each_product_apart() => _tenants[_other].ShouldContainOnly(new TenantId("initech"));

    [Fact] void should_skip_an_event_addressed_to_no_product() => _tenants.Keys.ShouldContainOnly(Examples.Product.Value, _other);
}

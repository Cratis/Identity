// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.Accounts;
using Cratis.Identity.Tenants;

namespace Cratis.Identity.for_ProductTenantsCallback;

[PerFactSpecificationLifecycle]
public class when_the_account_has_no_github_link : given.a_tenants_callback
{
    [Fact]
    async Task should_ask_the_product_for_an_account_linked_only_to_another_upstream()
    {
        account = account with
        {
            LinkedUpstreamKeys = [new LinkedUpstreamKey(new(Guid.NewGuid()), new(Guid.NewGuid()), new("https://accounts.google.com"), new("google-subject"), new("google-login"), DateTimeOffset.UnixEpoch)]
        };
        await Lookup(TestContext.Current.CancellationToken);
        var body = JsonElement.Parse(handler.RequestBody);
        body.GetProperty("identities").EnumerateArray().Select(_ => _.GetProperty("subject").GetString()).ShouldContainOnly("google-subject");
        body.TryGetProperty("github_id", out _).ShouldBeFalse();
        ((TenantsListed)result).Tenants.Select(_ => _.Id).ShouldContainOnly("one", "two");
    }

    [Fact]
    async Task should_not_call_the_product_for_an_account_without_links()
    {
        account = account with { LinkedUpstreamKeys = [] };
        await Lookup(TestContext.Current.CancellationToken);
        handler.Requests.ShouldBeEmpty();
        ((TenantsListed)result).Tenants.ShouldBeEmpty();
    }
}

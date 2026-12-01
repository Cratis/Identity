// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Cratis.Identity.Tenants;

namespace Cratis.Identity.for_ConsentPage;

public class when_the_account_has_one_tenant : Specification
{
    string _html;

    void Because()
    {
        var direct = new ResourceCatalog(Configurations.TwoResourceServers().AsOptions()).FindByAudience(Configurations.DirectAudience);
        _html = ConsentPage.Render(
            new Consent(
                "cratis-cli",
                "Client",
                new Uri("https://example.test/callback"),
                new Grant(direct, ["direct:read"]),
                [new SelectableTenant("cratis", "Cratis")],
                GitHubAccounts.Create(new("7d9d5c9e-0000-4000-8000-000000000001"), "Name", null, "1", "login"),
                []),
            "token");
    }

    [Fact] void should_not_ask_which_tenant() => _html.Contains("<legend>Tenant</legend>", StringComparison.Ordinal).ShouldBeFalse();
    [Fact] void should_not_offer_a_radio_button() => _html.Contains("type=\"radio\"", StringComparison.Ordinal).ShouldBeFalse();
    [Fact] void should_submit_the_tenant_unasked() => _html.Contains("name=\"consent_tenant\" value=\"cratis\"", StringComparison.Ordinal).ShouldBeTrue();
}

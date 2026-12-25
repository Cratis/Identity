// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Cratis.Identity.Tenants;

namespace Cratis.Identity.for_ConsentPage;

public class when_offering_another_account : Specification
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
                [],
                SwitchAccountUrl: "/.cratis/logout?redirect=https%3A%2F%2Fexample.test%2Fconnect%2Fauthorize%3Fa%3D1"),
            "token");
    }

    [Fact] void should_link_to_the_sign_out_that_returns_to_the_request() => _html.Contains("href=\"/.cratis/logout?redirect=https%3A%2F%2Fexample.test%2Fconnect%2Fauthorize%3Fa%3D1\"", StringComparison.Ordinal).ShouldBeTrue();
}

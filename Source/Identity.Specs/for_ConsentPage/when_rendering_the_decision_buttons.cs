// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Cratis.Identity.Tenants;

namespace Cratis.Identity.for_ConsentPage;

public class when_rendering_the_decision_buttons : Specification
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

    [Fact] void should_style_the_allow_button_as_primary() => _html.Contains("<button class=\"identity-button identity-button-primary\" type=\"submit\" name=\"consent_decision\" value=\"allow\">", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_style_the_deny_button_like_a_button() => _html.Contains("<button class=\"identity-button\" type=\"submit\" name=\"consent_decision\" value=\"deny\"", StringComparison.Ordinal).ShouldBeTrue();
}

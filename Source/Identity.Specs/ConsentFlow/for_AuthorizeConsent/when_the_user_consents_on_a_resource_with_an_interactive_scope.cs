// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Microsoft.AspNetCore.Http.HttpResults;
using OpenIddict.Abstractions;

namespace Cratis.Identity.ConsentFlow.for_AuthorizeConsent;

[PerFactSpecificationLifecycle]
public class when_the_user_consents_on_a_resource_with_an_interactive_scope : given.AuthorizeConsentDriver
{
    void Establish()
    {
        var options = Configurations.TwoResourceServers();
        options.Resources[0].Scopes.Single(_ => _.Name == "direct:content.write").RequiresInteractiveConsent = true;
        PolicyOverride = new GrantPolicy(new ResourceCatalog(options.AsOptions()));
    }

    [Theory]
    [InlineData("direct:read direct:content.write", "direct:read", "direct:content.write")]
    [InlineData("direct:read", "direct:read")]
    public async Task should_issue_only_the_requested_scopes_after_consent(string request, params string[] expectedScopes)
    {
        RequestedScopes = request;
        await Submit(Allow);
        ((SignInHttpResult)Result).Principal.GetScopes().ShouldContainOnly(expectedScopes);
    }
}

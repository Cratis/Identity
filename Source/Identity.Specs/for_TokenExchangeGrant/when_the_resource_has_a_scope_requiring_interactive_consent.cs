// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Http.HttpResults;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_TokenExchangeGrant;

[PerFactSpecificationLifecycle]
public class when_the_resource_has_a_scope_requiring_interactive_consent : given.a_token_exchange_request
{
    void Establish() => _options.Resources[0].Scopes.Single(_ => _.Name == "direct:content.write").RequiresInteractiveConsent = true;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_refuse_to_issue_the_scope_regardless_of_the_ceiling(bool configureCeiling)
    {
        _options.TokenExchange.Clients[0].Scopes = configureCeiling ? ["direct:read", "direct:content.write"] : [];
        var result = await Run(_ => _.Scope = "direct:read direct:content.write");
        ErrorOf(result).ShouldEqual(Errors.InvalidScope);
    }

    [Fact]
    async Task should_issue_only_the_requested_ordinary_scope_with_an_empty_ceiling()
    {
        _options.TokenExchange.Clients[0].Scopes = [];
        await Handle();
        _result.ShouldBeOfExactType<SignInHttpResult>();
        Issued.GetScopes().ShouldContainOnly("direct:read");
    }
}

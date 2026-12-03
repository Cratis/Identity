// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using System.Text.Json;
using Cratis.Identity.Authorization.TokenExchange;
using Cratis.Identity.DPoP;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.for_DPoP;

public class when_attaching_exchange_confirmation : Specification
{
    const string Thumbprint = "synthetic-thumbprint";

    [Fact]
    async Task should_replace_confirmation_on_the_issued_token_and_advertise_dpop()
    {
        var binding = new DPoPBinding { Jkt = Thumbprint };
        var context = ExchangeContext();
        await new AttachExchangeDPoPConfirmation(binding).HandleAsync(context);
        await new ApplyDPoPTokenResponse(binding).HandleAsync(new ApplyTokenResponseContext(context.Transaction));

        context.IsRejected.ShouldBeFalse();
        context.AccessTokenPrincipal.ShouldBeNull();
        var confirmation = context.IssuedTokenPrincipal.FindAll("cnf").Single();
        confirmation.ValueType.ShouldEqual("JSON");
        JsonElement.Parse(confirmation.Value).GetProperty("jkt").GetString().ShouldEqual(Thumbprint);
        context.Response.TokenType.ShouldEqual("DPoP");
    }

    [Fact]
    async Task should_drop_inherited_confirmation_when_no_proof_was_admitted()
    {
        var binding = new DPoPBinding();
        var context = ExchangeContext();
        await new AttachExchangeDPoPConfirmation(binding).HandleAsync(context);
        await new ApplyDPoPTokenResponse(binding).HandleAsync(new ApplyTokenResponseContext(context.Transaction));

        context.IsRejected.ShouldBeFalse();
        context.IssuedTokenPrincipal.HasClaim(claim => claim.Type == "cnf").ShouldBeFalse();
        context.Response.TokenType.ShouldEqual("Bearer");
    }

    [Theory]
    [InlineData(false, TokenExchangeConstants.AccessTokenType)]
    [InlineData(true, TokenExchangeConstants.JwtTokenType)]
    async Task should_reject_an_admitted_exchange_that_cannot_be_bound(bool hasPrincipal, string issuedTokenType)
    {
        var context = ExchangeContext();
        context.IssuedTokenType = issuedTokenType;
        if (!hasPrincipal) context.IssuedTokenPrincipal = null;

        await new AttachExchangeDPoPConfirmation(new DPoPBinding { Jkt = Thumbprint }).HandleAsync(context);

        context.Error.ShouldEqual(Errors.ServerError);
    }

    static ProcessSignInContext ExchangeContext() => new(new OpenIddictServerTransaction
    {
        EndpointType = OpenIddictServerEndpointType.Token,
        Logger = NullLogger.Instance,
        Options = new OpenIddictServerOptions(),
        Request = new OpenIddictRequest { GrantType = TokenExchangeConstants.GrantType },
        Response = new OpenIddictResponse { AccessToken = "synthetic-access-token", TokenType = "Bearer" }
    })
    {
        IssuedTokenType = TokenExchangeConstants.AccessTokenType,
        IssuedTokenPrincipal = new ClaimsPrincipal(new ClaimsIdentity("test")).SetClaim("cnf", "inherited-confirmation")
    };
}

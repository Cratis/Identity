// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.DPoP;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.for_DPoP;

public class when_applying_dpop_token_response : Specification
{
    [Fact]
    async Task should_withhold_tokens_when_admission_did_not_result_in_confirmation()
    {
        var transaction = new OpenIddictServerTransaction
        {
            EndpointType = OpenIddictServerEndpointType.Token,
            Logger = NullLogger.Instance,
            Options = new OpenIddictServerOptions(),
            Response = new OpenIddictResponse { AccessToken = "synthetic-access-token", RefreshToken = "synthetic-refresh-token", TokenType = "Bearer" }
        };
        var binding = new DPoPBinding { Jkt = "synthetic-thumbprint" };

        await new ApplyDPoPTokenResponse(binding).HandleAsync(new ApplyTokenResponseContext(transaction));

        transaction.Response.Error.ShouldEqual(Errors.ServerError);
        transaction.Response.AccessToken.ShouldBeNull();
        transaction.Response.RefreshToken.ShouldBeNull();
        transaction.Response.TokenType.ShouldBeNull();
    }
}

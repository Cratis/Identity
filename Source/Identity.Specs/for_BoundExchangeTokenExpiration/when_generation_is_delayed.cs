// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using Cratis.Identity.Authorization.TokenExchange;
using Cratis.Identity.given;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.for_BoundExchangeTokenExpiration;

public class when_generation_is_delayed
{
    [Theory]
    [InlineData(15, 25, false, 20)]
    [InlineData(10, 17, false, 17)]
    [InlineData(15, 17, true, 17)]
    [InlineData(16, 25, true, 25)]
    public async Task should_bound_generation_by_the_original_ceiling(int generationOffset, int expirationOffset, bool rejected, int finalOffset)
    {
        var start = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var clock = new FixedTimeProvider(start.AddSeconds(generationOffset));
        var transaction = new OpenIddictServerTransaction
        {
            EndpointType = OpenIddictServerEndpointType.Token,
            Request = new OpenIddictRequest { GrantType = TokenExchangeConstants.GrantType }
        };
        var context = new ProcessSignInContext(transaction)
        {
            Principal = Principal().SetClaim(BoundExchangeTokenExpiration.CeilingClaim, start.AddSeconds(20).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
            IssuedTokenPrincipal = Principal().SetExpirationDate(start.AddSeconds(expirationOffset))
        };

        await new BoundExchangeTokenExpiration(clock).HandleAsync(context);

        context.Error.ShouldEqual(rejected ? Errors.InvalidGrant : null);
        context.IssuedTokenPrincipal.GetExpirationDate().ShouldEqual(start.AddSeconds(finalOffset));
    }

    static ClaimsPrincipal Principal() => new(new ClaimsIdentity("test"));
}

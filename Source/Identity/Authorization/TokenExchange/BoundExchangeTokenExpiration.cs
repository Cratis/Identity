// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.Authorization.TokenExchange;

/// <summary>Applies the absolute subject ceiling to the prepared access token before generation and storage.</summary>
/// <param name="time">The shared clock.</param>
internal sealed class BoundExchangeTokenExpiration(TimeProvider time) : IOpenIddictServerHandler<ProcessSignInContext>
{
    /// <summary>The internal sign-in claim stripped from the access token by OpenIddict.</summary>
    internal const string CeilingClaim = Claims.Prefixes.Private + "exchange_ceiling";

    /// <summary>Gets the generation boundary after OpenIddict has prepared its relative expiration.</summary>
    internal static OpenIddictServerHandlerDescriptor Descriptor { get; } = OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
        .UseScopedHandler<BoundExchangeTokenExpiration>()
        .SetOrder(OpenIddictServerHandlers.GenerateIssuedToken.Descriptor.Order - 1)
        .Build();

    /// <inheritdoc/>
    public ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (context.EndpointType != OpenIddictServerEndpointType.Token || !string.Equals(context.Request.GrantType, TokenExchangeConstants.GrantType, StringComparison.Ordinal))
        {
            return ValueTask.CompletedTask;
        }

        if (ReadCeiling(context.Principal) is not { } ceiling || context.IssuedTokenPrincipal?.GetExpirationDate() is not { } expires)
        {
            Refuse(context);
            return ValueTask.CompletedTask;
        }

        var now = time.GetUtcNow();
        if (HasInsufficientLifetime(now, ceiling) || HasInsufficientLifetime(now, expires))
        {
            Refuse(context);
        }
        else if (expires > ceiling)
        {
            context.IssuedTokenPrincipal.SetExpirationDate(ceiling);
        }

        return ValueTask.CompletedTask;
    }

    static DateTimeOffset? ReadCeiling(ClaimsPrincipal? principal) =>
        long.TryParse(principal?.GetClaim(CeilingClaim), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds()
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;

    static bool HasInsufficientLifetime(DateTimeOffset now, DateTimeOffset expires) => expires - now < AccessTokenIdentity.MinimumExchangeLifetime;

    static void Refuse(ProcessSignInContext context) => context.Reject(Errors.InvalidGrant, TokenExchangeGrant.InvalidSubjectDescription);
}

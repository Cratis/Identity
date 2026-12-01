// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;
using static OpenIddict.Server.OpenIddictServerHandlers.Protection;

namespace Cratis.Identity.Authorization;

/// <summary>Preserves stock entry validation except for refresh-token status, which must not mutate before client admission.</summary>
/// <param name="tokens">The token manager.</param>
internal sealed class ValidateRefreshTokenEntry(IOpenIddictTokenManager tokens) : IOpenIddictServerHandler<ValidateTokenContext>
{
    readonly ValidateTokenEntry _stock = new(tokens);

    /// <summary>Gets the replacement for the stock handler with identical filters and order.</summary>
    internal static OpenIddictServerHandlerDescriptor Descriptor { get; } = OpenIddictServerHandlerDescriptor.CreateBuilder<ValidateTokenContext>()
        .AddFilter<OpenIddictServerHandlerFilters.RequireDegradedModeDisabled>()
        .AddFilter<OpenIddictServerHandlerFilters.RequireTokenStorageEnabled>()
        .AddFilter<OpenIddictServerHandlerFilters.RequireTokenIdResolved>()
        .UseScopedHandler<ValidateRefreshTokenEntry>()
        .SetOrder(ValidateTokenEntry.Descriptor.Order)
        .SetType(OpenIddictServerHandlerType.Custom)
        .Build();

    /// <inheritdoc/>
    public async ValueTask HandleAsync(ValidateTokenContext context)
    {
        if (context.Principal?.HasTokenType(TokenTypeIdentifiers.RefreshToken) != true)
        {
            await _stock.HandleAsync(context);
            return;
        }

        var renewal = IsRenewal(context);

        // A redeemed entry must still reach revocation: revoking a consumed token fences the whole family.
        var allowRedeemed = renewal || context.EndpointType == OpenIddictServerEndpointType.Revocation;
        if (!await IsLive(context, allowRedeemed))
        {
            context.Reject(renewal ? Errors.InvalidGrant : Errors.InvalidToken, "The refresh token is no longer valid.");
        }
    }

    static bool IsRenewal(ValidateTokenContext context) =>
        context.EndpointType == OpenIddictServerEndpointType.Token && context.Transaction.Request?.IsRefreshTokenGrantType() == true;

    async ValueTask<bool> IsLive(ValidateTokenContext context, bool allowRedeemed)
    {
        var entry = await tokens.FindByIdAsync(context.TokenId!, context.CancellationToken);
        if (entry is null) return false;
        if (await tokens.HasStatusAsync(entry, Statuses.Valid, context.CancellationToken)) return true;
        return allowRedeemed && await tokens.HasStatusAsync(entry, Statuses.Redeemed, context.CancellationToken);
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.Authorization;

/// <summary>Preserves the private device-code reuse policy before stock entry validation.</summary>
/// <param name="tokens">The <see cref="IOpenIddictTokenManager"/>.</param>
/// <param name="grants">The <see cref="GrantRevocation"/>.</param>
internal class RevokeGrantOnRefreshTokenReuse(IOpenIddictTokenManager tokens, GrantRevocation grants) : IOpenIddictServerHandler<ValidateTokenContext>
{
    /// <summary>
    /// Gets the descriptor. It carries the same filters as OpenIddict's token-entry validation and runs just before it.
    /// </summary>
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ValidateTokenContext>()
            .AddFilter<OpenIddictServerHandlerFilters.RequireDegradedModeDisabled>()
            .AddFilter<OpenIddictServerHandlerFilters.RequireTokenStorageEnabled>()
            .AddFilter<OpenIddictServerHandlerFilters.RequireTokenIdResolved>()
            .UseScopedHandler<RevokeGrantOnRefreshTokenReuse>()
            .SetOrder(OpenIddictServerHandlers.Protection.ValidateTokenEntry.Descriptor.Order - 1)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    /// <inheritdoc/>
    public async ValueTask HandleAsync(ValidateTokenContext context)
    {
        if (context.Principal?.HasTokenType(TokenTypeIdentifiers.Private.DeviceCode) != true ||
            string.IsNullOrEmpty(context.TokenId) ||
            string.IsNullOrEmpty(context.AuthorizationId) ||
            await tokens.FindByIdAsync(context.TokenId, context.CancellationToken) is not { } token ||
            !await tokens.HasStatusAsync(token, Statuses.Redeemed, context.CancellationToken))
        {
            // Anything else is left to OpenIddict's own token-entry validation.
            return;
        }

        await grants.Revoke(context.AuthorizationId, RevocationReason.Revoked, context.CancellationToken);
        context.Reject(error: Errors.InvalidGrant, description: "The device authorization is no longer valid.");
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Authorization.TokenExchange;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.DPoP;

/// <summary>Attaches sender confirmation to the access token prepared by token exchange.</summary>
/// <param name="binding">The admitted request binding.</param>
internal sealed class AttachExchangeDPoPConfirmation(DPoPBinding binding) : IOpenIddictServerHandler<ProcessSignInContext>
{
    /// <summary>Gets the descriptor after exchange principal preparation, before token generation.</summary>
    internal static OpenIddictServerHandlerDescriptor Descriptor { get; } = OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
        .UseScopedHandler<AttachExchangeDPoPConfirmation>()
        .SetOrder(OpenIddictServerHandlers.PrepareIssuedTokenPrincipal.Descriptor.Order + 1)
        .Build();

    /// <inheritdoc/>
    public ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (context.EndpointType != OpenIddictServerEndpointType.Token || !string.Equals(context.Request.GrantType, TokenExchangeConstants.GrantType, StringComparison.Ordinal))
        {
            return ValueTask.CompletedTask;
        }

        if (context.IssuedTokenType == TokenExchangeConstants.AccessTokenType && context.IssuedTokenPrincipal is { Identity: ClaimsIdentity } principal)
        {
            binding.AttachConfirmation(principal);
        }
        else if (binding.Jkt is not null)
        {
            context.Reject(Errors.ServerError);
        }

        return ValueTask.CompletedTask;
    }
}

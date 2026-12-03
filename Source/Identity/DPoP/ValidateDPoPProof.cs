// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization.TokenExchange;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.DPoP;

/// <summary>Validates DPoP bindings for authorization-code, device-code and token-exchange grants.</summary>
/// <param name="admission">The shared admission service.</param>
internal sealed class ValidateDPoPProof(DPoPAdmission admission) : IOpenIddictServerHandler<ProcessSignInContext>, IOpenIddictServerHandler<ValidateTokenRequestContext>
{
    /// <summary>Gets the descriptor immediately before refresh admission and stock redemption.</summary>
    internal static OpenIddictServerHandlerDescriptor Descriptor { get; } = OpenIddictServerHandlerDescriptor.CreateBuilder<ProcessSignInContext>()
        .UseScopedHandler<ValidateDPoPProof>()
        .SetOrder(OpenIddictServerHandlers.RedeemTokenEntry.Descriptor.Order - 2)
        .Build();

    /// <summary>Gets the exchange descriptor after client and scope validation, before the subject token is consumed.</summary>
    internal static OpenIddictServerHandlerDescriptor ExchangeDescriptor { get; } = OpenIddictServerHandlerDescriptor.CreateBuilder<ValidateTokenRequestContext>()
        .UseScopedHandler<ValidateDPoPProof>()
        .SetOrder(OpenIddictServerHandlers.Exchange.ValidateGrantedScopes.Descriptor.Order + 2)
        .SetType(OpenIddictServerHandlerType.Custom)
        .Build();

    /// <inheritdoc/>
    public async ValueTask HandleAsync(ValidateTokenRequestContext context)
    {
        if (context.EndpointType == OpenIddictServerEndpointType.Token && string.Equals(context.Request.GrantType, TokenExchangeConstants.GrantType, StringComparison.Ordinal))
        {
            await admission.Admit(context);
        }
    }

    /// <inheritdoc/>
    public async ValueTask HandleAsync(ProcessSignInContext context)
    {
        if (context.EndpointType == OpenIddictServerEndpointType.Token && (context.Request.IsAuthorizationCodeGrantType() || context.Request.IsDeviceCodeGrantType()))
        {
            await admission.Admit(context);
        }
    }
}

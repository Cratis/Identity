// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.DPoP;

/// <summary>Advertises DPoP only when the access token was bound.</summary>
/// <param name="binding">The admitted binding.</param>
internal sealed class ApplyDPoPTokenResponse(DPoPBinding binding) : IOpenIddictServerHandler<ApplyTokenResponseContext>
{
    /// <summary>Gets the descriptor before ASP.NET response serialization.</summary>
    internal static OpenIddictServerHandlerDescriptor Descriptor { get; } = OpenIddictServerHandlerDescriptor.CreateBuilder<ApplyTokenResponseContext>()
        .UseScopedHandler<ApplyDPoPTokenResponse>()
        .SetOrder(int.MinValue + 100_000)
        .Build();

    /// <inheritdoc/>
    public ValueTask HandleAsync(ApplyTokenResponseContext context)
    {
        var response = context.Response;
        if (binding.Jkt is null || !string.IsNullOrEmpty(response.Error) || string.IsNullOrEmpty(response.AccessToken))
        {
            return ValueTask.CompletedTask;
        }

        if (binding.ConfirmationAttached)
        {
            response.TokenType = "DPoP";
        }
        else
        {
            context.Response = new OpenIddictResponse { Error = Errors.ServerError };
        }

        return ValueTask.CompletedTask;
    }
}

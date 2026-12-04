// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using System.Text.Json;
using OpenIddict.Abstractions;

namespace Cratis.Identity.DPoP;

/// <summary>Request-scoped binding installed only after the shared replay reservation succeeds.</summary>
internal sealed class DPoPBinding
{
    /// <summary>Gets or sets the verified key thumbprint.</summary>
    internal string? Jkt { get; set; }

    /// <summary>Gets whether confirmation was attached to the token principal.</summary>
    internal bool ConfirmationAttached { get; private set; }

    /// <summary>Replaces any inherited confirmation with the admitted key, if present.</summary>
    /// <param name="principal">The principal that will be serialized as the access token.</param>
    internal void AttachConfirmation(ClaimsPrincipal principal)
    {
        principal.SetClaims("cnf", []);
        if (Jkt is not { } jkt) return;

        principal.SetClaim("cnf", JsonSerializer.SerializeToElement(new { jkt }));
        ConfirmationAttached = true;
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Cratis.Arc.Identity;
using Cratis.Identity.Configuration;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Development;

/// <summary>
/// Stands in for the verified forwarded identity AuthProxy provides, for the local-development profile only: every request is
/// the configured local person, signed in now.
/// </summary>
/// <param name="options">The options monitor.</param>
/// <param name="logger">The logger factory.</param>
/// <param name="encoder">The URL encoder.</param>
/// <param name="development">The <see cref="DevelopmentOptions"/> of the applied profile.</param>
/// <param name="time">The clock.</param>
internal sealed class DevelopmentForwardedIdentity(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    DevelopmentOptions development,
    TimeProvider time) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    /// <inheritdoc/>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var person = development.SignInAs;
        if (string.IsNullOrWhiteSpace(person.Subject))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity("development");
        identity.AddClaim(new Claim(MicrosoftIdentityPlatformClaims.IdentityProvider, person.Provider));
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, person.Subject));
        identity.AddClaim(new Claim(ClaimTypes.Name, person.Name));
        identity.AddClaim(new Claim(ProxyIdentity.AuthenticationTimeClaim, time.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

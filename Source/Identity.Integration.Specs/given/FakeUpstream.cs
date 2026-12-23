// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Cratis.Arc;
using Cratis.Arc.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Integration.given;

/// <summary>
/// Replaces AuthProxy: the request names the person in <see cref="UserHeader"/>, and this stands in for the verified forwarded
/// identity AuthProxy would sign for that person. The sign-in itself is the production login.
/// </summary>
/// <param name="options">The options monitor.</param>
/// <param name="logger">The logger factory.</param>
/// <param name="encoder">The URL encoder.</param>
internal class FakeUpstream(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string UserHeader = "x-spec-github-user";
    public const long DefaultUserId = 134365;
    public const string DefaultUser = "134365:einari";

    /// <summary>Replaces the forwarded identity verification of the host with this stand-in, and trusts it.</summary>
    /// <param name="services">The services.</param>
    public static void ReplaceAuthProxy(IServiceCollection services)
    {
        services.Configure<ArcOptions>(arc =>
        {
            arc.TrustForwardedIdentityHeaders = true;
            arc.ForwardedIdentity.Enabled = true;
        });
        services.PostConfigure<AuthenticationOptions>(authentication =>
        {
            var scheme = authentication.Schemes.Single(_ => _.Name == MicrosoftIDentityPlatformAuthHandler.SchemeName);
            scheme.HandlerType = typeof(FakeUpstream);
        });
    }

    /// <inheritdoc/>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserHeader, out var header))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var user = header.ToString().Split(':');
        var authenticated = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var identity = new ClaimsIdentity("spec");
        identity.AddClaim(new Claim(MicrosoftIdentityPlatformClaims.IdentityProvider, "GitHub"));
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user[0]));
        identity.AddClaim(new Claim(ClaimTypes.Name, user[1]));
        identity.AddClaim(new Claim("auth_time", authenticated));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

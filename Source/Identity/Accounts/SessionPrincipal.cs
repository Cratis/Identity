// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using Cratis.Identity.Authorization;
using Cratis.Identity.Contracts;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.Accounts;

/// <summary>
/// Creates and reads the principal stored in the Identity site session cookie.
/// </summary>
internal static class SessionPrincipal
{
    /// <summary>
    /// Creates the session principal for an account.
    /// </summary>
    /// <param name="account">The signed-in <see cref="Account"/>.</param>
    /// <param name="upstreamScheme">The upstream scheme the account signed in through.</param>
    /// <param name="authTime">When the upstream authentication of this session was verified.</param>
    /// <param name="link">The account link the sign-in authenticated through; a session without one is refused on use.</param>
    /// <returns>The session <see cref="ClaimsPrincipal"/>.</returns>
    public static ClaimsPrincipal For(Account account, string upstreamScheme, DateTimeOffset authTime, Guid? link = null)
    {
        var identity = new ClaimsIdentity(upstreamScheme, Claims.Name, Claims.Role);
        identity.AddClaim(new Claim(Claims.Subject, account.Id.Value));
        identity.AddClaim(new Claim("sid", Guid.NewGuid().ToString("N")));
        AuthenticatingLink.Stamp(identity, link);
        identity.AddClaim(new Claim(Claims.Name, account.Name.Value));
        if (account.LinkFor(GitHubConnection.Issuer) is { } gitHub)
        {
            identity.AddClaim(new Claim(IdentityClaims.GitHubId, gitHub.IdpSub.Value));
            identity.AddClaim(new Claim(IdentityClaims.GitHubLogin, gitHub.Login.Value));
        }

        if (account.DisplayLogin() is { } login)
        {
            identity.AddClaim(new Claim(Claims.PreferredUsername, login.Value));
        }

        identity.AddClaim(new Claim(Claims.AuthenticationTime, authTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64));
        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Gets the upstream authentication time of a session principal.
    /// </summary>
    /// <param name="principal">The session <see cref="ClaimsPrincipal"/>.</param>
    /// <returns>The authentication time, or <see langword="null"/> if it is missing, malformed or out of range (such a session must sign in again).</returns>
    public static DateTimeOffset? AuthTime(ClaimsPrincipal principal) =>
        long.TryParse(principal.FindFirst(Claims.AuthenticationTime)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
        && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds() ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    /// <summary>Authenticates the local cookie, not the ambient request principal.</summary>
    /// <param name="context">The endpoint request.</param>
    /// <returns>The authenticated local session principal, if any.</returns>
    public static async Task<ClaimsPrincipal?> Authenticate(HttpContext? context)
    {
        if (context is null)
        {
            return null;
        }

        var result = await context.AuthenticateAsync(IdentitySchemes.Session);
        return result.Succeeded &&
            string.Equals(result.Ticket?.AuthenticationScheme, IdentitySchemes.Session, StringComparison.Ordinal) &&
            result.Principal?.Identity?.IsAuthenticated == true ? result.Principal : null;
    }

    /// <summary>Gets the canonical account subject from one authenticated local session identity.</summary>
    /// <param name="principal">The principal already authenticated by the local session scheme or supplied by a trusted ceremony.</param>
    /// <returns>The canonical account subject, or <see langword="null"/> for a missing or ambiguous subject.</returns>
    public static AccountSubject? Subject(ClaimsPrincipal principal)
    {
        if (principal.Identities.Take(2).ToArray() is not [{ IsAuthenticated: true } identity])
        {
            return null;
        }

        var claims = identity.FindAll(Claims.Subject).Concat(identity.FindAll(ClaimTypes.NameIdentifier));
        var value = claims.FirstOrDefault()?.Value;
        return AccountSubject.TryParse(value, out var subject) && claims.All(claim => claim.Value == value) ? subject : null;
    }

    /// <summary>Gets the account identifier of a trusted session principal.</summary>
    /// <param name="principal">The session principal.</param>
    /// <returns>The canonical account identifier, if any.</returns>
    public static string? AccountId(ClaimsPrincipal principal) => Subject(principal)?.Value;

    /// <summary>Gets the opaque identifier of this browser session.</summary>
    /// <param name="principal">The session principal.</param>
    /// <returns>The session identifier, or null for a session created before session identifiers were introduced.</returns>
    public static string? SessionId(ClaimsPrincipal principal) => principal.FindFirst("sid")?.Value;
}

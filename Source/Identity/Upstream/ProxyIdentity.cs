// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Identity;
using Cratis.Identity.Accounts;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Accounts;

namespace Cratis.Identity.Upstream;

/// <summary>
/// Reads the identity a trusted AuthProxy forwarded, after Arc has verified it, into what Identity signs an account in with.
/// </summary>
/// <remarks>
/// The account is found by issuer and subject, never by e-mail address. The issuer comes from <see cref="ProxyLoginOptions"/>
/// for the provider name AuthProxy forwarded, so a forwarded value cannot name an issuer of its own.
/// </remarks>
internal static class ProxyIdentity
{
    /// <summary>
    /// The claim AuthProxy forwards with the time the person authenticated, in Unix seconds.
    /// </summary>
    public const string AuthenticationTimeClaim = "auth_time";

    static readonly TimeSpan _clockSkew = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Reads a verified forwarded identity.
    /// </summary>
    /// <param name="forwarded">The principal Arc authenticated from the verified forwarded identity.</param>
    /// <param name="options">The <see cref="ProxyLoginOptions"/>.</param>
    /// <param name="time">The <see cref="TimeProvider"/>.</param>
    /// <param name="operationId">The id of this sign-in operation.</param>
    /// <returns>The verified authentication and the observed profile.</returns>
    /// <exception cref="AccountOperationRefused">The identity names no known provider, no subject or no authentication time.</exception>
    public static (VerifiedAuthentication Authentication, ObservedProfile Profile) From(ClaimsPrincipal forwarded, ProxyLoginOptions options, TimeProvider time, FactId operationId)
    {
        var (issuer, subject) = Identify(forwarded, options);
        var authTime = AuthTime(forwarded, time);
        var email = forwarded.FindFirst(ClaimTypes.Email)?.Value ?? forwarded.FindFirst("email")?.Value;
        var name = forwarded.FindFirst(ClaimTypes.Name)?.Value;
        var display = string.IsNullOrWhiteSpace(name) ? subject.Value : name;
        var authentication = new VerifiedAuthentication(ConnectionFor(issuer), issuer, subject, authTime, operationId);
        return (authentication, new ObservedProfile(string.IsNullOrWhiteSpace(email) ? null : new Email(email), new PersonalName(display), new Login(display)));
    }

    /// <summary>
    /// Gets the issuer and subject of a verified forwarded identity.
    /// </summary>
    /// <param name="forwarded">The principal Arc authenticated from the verified forwarded identity.</param>
    /// <param name="options">The <see cref="ProxyLoginOptions"/>.</param>
    /// <returns>The issuer and the subject.</returns>
    /// <exception cref="AccountOperationRefused">The identity names no known provider or no subject.</exception>
    public static (UpstreamIssuer Issuer, UpstreamSubject Subject) Identify(ClaimsPrincipal forwarded, ProxyLoginOptions options)
    {
        var provider = forwarded.FindFirst(MicrosoftIdentityPlatformClaims.IdentityProvider)?.Value;
        if (string.IsNullOrWhiteSpace(provider) || !options.TryGetIssuer(provider, out var issuer))
        {
            throw new AccountOperationRefused("unsupported_upstream_provider");
        }

        // A principal that carries two different subjects is ambiguous, and an ambiguous identity signs nobody in.
        var subjects = forwarded.FindAll(ClaimTypes.NameIdentifier).Select(claim => claim.Value).Distinct(StringComparer.Ordinal).Take(2).ToArray();
        if (subjects is not [var subject])
        {
            throw new AccountOperationRefused("invalid_upstream_subject");
        }

        try
        {
            return (new UpstreamIssuer(issuer), UpstreamSubject.Create(subject));
        }
        catch (InvalidAccountValue)
        {
            throw new AccountOperationRefused("invalid_upstream_subject");
        }
    }

    /// <summary>
    /// Gets the connection a link is recorded under for an issuer. It is the same for every sign-in with that issuer.
    /// </summary>
    /// <param name="issuer">The issuer.</param>
    /// <returns>The connection id.</returns>
    public static ConnectionId ConnectionFor(UpstreamIssuer issuer)
    {
        // GitHub accounts recorded before proxy login keep the connection they were recorded under.
        if (string.Equals(issuer.Value, GitHubConnection.Issuer, StringComparison.Ordinal))
        {
            return GitHubConnection.FixedConnectionId;
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"cratis-identity-proxy-login:{issuer.Value}"));
        var bytes = hash.AsSpan(0, 16);
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new ConnectionId(new Guid(bytes));
    }

    static DateTimeOffset AuthTime(ClaimsPrincipal forwarded, TimeProvider time)
    {
        // AuthProxy records the time of authentication only when it challenged for fresh authentication, so an ordinary session carries none. Such a
        // person has just been signed in by AuthProxy's session, and the time is now; one that carries a time that cannot be read is refused.
        var claim = forwarded.FindFirst(AuthenticationTimeClaim)?.Value;
        if (claim is null)
        {
            return time.GetUtcNow();
        }

        if (!long.TryParse(claim, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ||
            seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
        {
            throw new AccountOperationRefused("invalid_authentication_time");
        }

        var authTime = DateTimeOffset.FromUnixTimeSeconds(seconds);
        if (authTime > time.GetUtcNow() + _clockSkew)
        {
            throw new AccountOperationRefused("invalid_authentication_time");
        }

        return authTime;
    }
}

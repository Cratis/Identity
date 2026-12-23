// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using Cratis.Arc.Identity;
using Cratis.Identity.Accounts;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_ProxyIdentity.given;

public class a_forwarded_identity : Specification
{
    protected static readonly DateTimeOffset _now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    protected ProxyLoginOptions _options;
    protected Identity.given.FixedTimeProvider _time;

    void Establish()
    {
        _options = new() { Enabled = true };
        _time = new(_now);
    }

    protected static ClaimsPrincipal Forwarded(string? provider, string? subject, DateTimeOffset? authenticatedAt = null, string? name = "Synthetic Person", string? email = null, params Claim[] extra)
    {
        var claims = new List<Claim>();
        if (provider is not null)
        {
            claims.Add(new(MicrosoftIdentityPlatformClaims.IdentityProvider, provider));
        }

        if (subject is not null)
        {
            claims.Add(new(ClaimTypes.NameIdentifier, subject));
        }

        if (name is not null)
        {
            claims.Add(new(ClaimTypes.Name, name));
        }

        if (email is not null)
        {
            claims.Add(new("email", email));
        }

        if (authenticatedAt is { } at)
        {
            claims.Add(new(ProxyIdentity.AuthenticationTimeClaim, at.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));
        }

        claims.AddRange(extra);
        return new(new ClaimsIdentity(claims, "MicrosoftIdentityPlatform"));
    }

    private protected (VerifiedAuthentication Authentication, ObservedProfile Profile) Read(ClaimsPrincipal forwarded) =>
        ProxyIdentity.From(forwarded, _options, _time, FactId.New());

    protected Exception? Refusal(ClaimsPrincipal forwarded)
    {
        try
        {
            Read(forwarded);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

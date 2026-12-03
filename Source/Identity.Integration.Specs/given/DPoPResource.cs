// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Cratis.Identity.Integration.given;

/// <summary>Test-only check of token-to-proof binding; does not enforce resource nonces or replay.</summary>
internal static class DPoPResource
{
    /// <summary>Checks the proof for an access token already validated against the issuer's keys.</summary>
    /// <param name="token">The validated access token.</param>
    /// <param name="scheme">The presented authorization scheme.</param>
    /// <param name="proof">The presented proof.</param>
    /// <param name="method">The expected HTTP method.</param>
    /// <param name="uri">The expected resource URI.</param>
    /// <returns>Whether proof of possession matches the token and request.</returns>
    [SuppressMessage("Security", "CA5404", Justification = "A DPoP proof (RFC 9449) carries no issuer, audience or expiration. The key is bound to the token's cnf.jkt, and htm, htu and ath are checked before the signature. Test-only checker.")]
    internal static async Task<bool> Accepts(JsonWebToken token, string scheme, string proof, string method, string uri)
    {
        if (scheme != "DPoP") return false;
        if (!TryGetThumbprint(token, out var jkt)) return false;

        var jwt = new JsonWebToken(proof);
        if (!jwt.TryGetHeaderValue<JsonElement>("jwk", out var publicKey)) return false;
        var key = new JsonWebKey(publicKey.GetRawText());
        if (!key.CanComputeJwkThumbprint() || Base64UrlEncoder.Encode(key.ComputeJwkThumbprint()) != jkt) return false;
        if (!MatchesRequest(jwt, token.EncodedToken, method, uri)) return false;

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(proof, new TokenValidationParameters
        {
            IssuerSigningKey = key,
            ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
            ValidTypes = ["dpop+jwt"],
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        });
        return result.IsValid;
    }

    static bool TryGetThumbprint(JsonWebToken token, out string? thumbprint)
    {
        thumbprint = null;
        if (!token.TryGetPayloadValue<JsonElement>("cnf", out var cnf)) return false;
        if (cnf.ValueKind != JsonValueKind.Object || !cnf.TryGetProperty("jkt", out var jkt)) return false;
        thumbprint = jkt.GetString();
        return thumbprint is not null;
    }

    static bool MatchesRequest(JsonWebToken proof, string accessToken, string method, string uri) =>
        proof.TryGetPayloadValue<string>("htm", out var htm) && htm == method &&
        proof.TryGetPayloadValue<string>("htu", out var htu) && htu == uri &&
        proof.TryGetPayloadValue<string>("ath", out var ath) && ath == Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(accessToken)));
}

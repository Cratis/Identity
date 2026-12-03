// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.Configuration;
using Cratis.Identity.DPoP;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.for_ValidateDPoPProof.given;

public class a_token_exchange_request : for_DPoPProofValidator.given.a_signed_proof
{
    private protected const string ExchangeGrant = "urn:ietf:params:oauth:grant-type:token-exchange";
    private protected const string ClientId = "exchange-client";
    private protected const string Origin = "https://identity.example";

    private protected Request NewRequest(string grant = ExchangeGrant, bool includeProof = true, bool validSignature = true, string? nonce = null, bool reserve = true)
    {
        var replay = Substitute.For<IDPoPReplayStore>();
        replay.TryReserve(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(reserve);
        var time = new Clock();
        var nonces = new DPoPNonce(new EphemeralDataProtectionProvider(), time);
        var jkt = Base64UrlEncoder.Encode(new ECDsaSecurityKey(_key).ComputeJwkThumbprint());
        var http = new DefaultHttpContext();
        if (includeProof)
        {
            http.Request.Headers["DPoP"] = Proof(nonce == "valid" ? nonces.Issue(Origin, jkt) : nonce, validSignature);
        }

        var transaction = new OpenIddictServerTransaction
        {
            EndpointType = OpenIddictServerEndpointType.Token,
            Logger = NullLogger.Instance,
            Options = new OpenIddictServerOptions(),
            Request = new OpenIddictRequest { GrantType = grant, ClientId = ClientId }
        };
        transaction.SetProperty(typeof(HttpRequest).FullName, new WeakReference<HttpRequest>(http.Request));
        var options = new IdentityOptions { DPoP = new DPoPOptions { Enabled = true, PublicTokenEndpoint = Endpoint } };
        var binding = new DPoPBinding();
        var admission = new DPoPAdmission(_validator, nonces, replay, binding, Options.Create(options), time);
        return new(new ValidateDPoPProof(admission), replay, binding, new ValidateTokenRequestContext(transaction), http, options.DPoP, jkt);
    }

    string Proof(string? nonce, bool validSignature)
    {
        var payload = new Dictionary<string, object>(_payload);
        if (nonce is not null) payload["nonce"] = nonce;
        var proof = Sign(payload: JsonSerializer.Serialize(payload));
        if (validSignature) return proof;
        var start = proof.LastIndexOf('.') + 1;
        return proof[..start] + (proof[start] == 'A' ? 'B' : 'A') + proof[(start + 1)..];
    }

    private protected sealed record Request(ValidateDPoPProof Handler, IDPoPReplayStore Replay, DPoPBinding Binding, ValidateTokenRequestContext Context, DefaultHttpContext Http, DPoPOptions Policy, string Jkt);

    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeSeconds(Now);
    }
}

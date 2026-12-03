// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.IdentityModel.JsonWebTokens;

namespace Cratis.Identity.Integration.for_TokenExchange;

[Collection(DPoPExchangeCollection.Name)]
[Requirement(Requirements.DPoPIssuance)]
[Requirement(Requirements.DPoPNonce)]
[Requirement(Requirements.DPoPReplay)]
public class when_exchanging_with_a_dpop_proof(DPoPExchangeIdentityHost host)
{
    static readonly (string Id, string Secret) _client = (ExternalIssuer.ClientId, ExternalIssuer.ClientSecret);

    [Fact]
    public async Task should_issue_a_sender_bound_token_after_challenging_without_consuming_the_subject_token()
    {
        var browser = await LinkedBrowser();
        using var sender = new DPoPSender();
        var exchange = Exchange(host.External.SubjectToken());
        using var challenge = await DPoPSender.Send(browser, exchange, sender.Sign(), _client);
        await ShouldRefuse(challenge, "use_dpop_nonce");
        var proof = sender.Sign(challenge);

        using var response = await DPoPSender.Send(browser, exchange, proof, _client);
        response.StatusCode.ShouldEqual(HttpStatusCode.OK);
        var body = await Browser.ReadJson(response);
        body.GetProperty("token_type").GetString().ShouldEqual("DPoP");
        body.GetProperty("issued_token_type").GetString().ShouldEqual("urn:ietf:params:oauth:token-type:access_token");
        body.TryGetProperty("refresh_token", out _).ShouldBeFalse();
        var accessToken = body.GetProperty("access_token").GetString()!;
        var validated = await AccessTokens.Validate(browser, accessToken);
        validated.IsValid.ShouldBeTrue();
        var token = (JsonWebToken)validated.SecurityToken;
        token.GetPayloadValue<JsonElement>("cnf").GetProperty("jkt").GetString().ShouldEqual(sender.Jkt);
        token.TryGetPayloadValue<JsonElement>("act", out _).ShouldBeFalse();

        await ShouldMatchBearerExchange(browser, token);
        await ShouldRequireTheProvenSender(sender, token);

        using var replay = await DPoPSender.Send(browser, Exchange(host.External.SubjectToken()), proof, _client);
        await ShouldRefuse(replay, "invalid_dpop_proof");
    }

    [Fact]
    public async Task should_refuse_an_invalid_signature_without_consuming_the_subject_token()
    {
        var browser = await LinkedBrowser();
        using var sender = new DPoPSender();
        var exchange = Exchange(host.External.SubjectToken());
        var proof = sender.Sign();
        var start = proof.LastIndexOf('.') + 1;
        var invalid = proof[..start] + (proof[start] == 'A' ? 'B' : 'A') + proof[(start + 1)..];
        using var refusal = await DPoPSender.Send(browser, exchange, invalid, _client);
        await ShouldRefuse(refusal, "invalid_dpop_proof");

        using var response = await sender.Prove(browser, exchange, _client);
        response.StatusCode.ShouldEqual(HttpStatusCode.OK);
        (await Browser.ReadJson(response)).GetProperty("token_type").GetString().ShouldEqual("DPoP");
    }

    async Task ShouldMatchBearerExchange(Browser browser, JsonWebToken bound)
    {
        using var response = await DPoPSender.Send(browser, Exchange(host.External.SubjectToken()), null, _client);
        response.StatusCode.ShouldEqual(HttpStatusCode.OK);
        var body = await Browser.ReadJson(response);
        body.GetProperty("token_type").GetString().ShouldEqual("Bearer");
        var bearer = new JsonWebToken(body.GetProperty("access_token").GetString());
        bearer.TryGetPayloadValue<JsonElement>("cnf", out _).ShouldBeFalse();
        bound.Audiences.Single().ShouldEqual(bearer.Audiences.Single());
        bound.GetClaim("tid").Value.ShouldEqual(bearer.GetClaim("tid").Value);
        bound.GetClaim("azp").Value.ShouldEqual(bearer.GetClaim("azp").Value);
    }

    static async Task ShouldRequireTheProvenSender(DPoPSender sender, JsonWebToken token)
    {
        using var otherSender = new DPoPSender();
        var proof = sender.SignForResource("GET", IdentityHost.DirectMcp, token.EncodedToken);
        var otherProof = otherSender.SignForResource("GET", IdentityHost.DirectMcp, token.EncodedToken);
        (await DPoPResource.Accepts(token, "DPoP", proof, "GET", IdentityHost.DirectMcp)).ShouldBeTrue();
        (await DPoPResource.Accepts(token, "Bearer", proof, "GET", IdentityHost.DirectMcp)).ShouldBeFalse();
        (await DPoPResource.Accepts(token, "DPoP", otherProof, "GET", IdentityHost.DirectMcp)).ShouldBeFalse();
    }

    static async Task ShouldRefuse(HttpResponseMessage response, string error)
    {
        response.StatusCode.ShouldEqual(HttpStatusCode.BadRequest);
        var body = await Browser.ReadJson(response);
        body.GetProperty("error").GetString().ShouldEqual(error);
        body.TryGetProperty("access_token", out _).ShouldBeFalse();
    }

    async Task<Browser> LinkedBrowser()
    {
        var browser = host.CreateBrowser();
        var (verifier, challenge) = Browser.Pkce();
        var (status, _) = await browser.RedeemCode(await browser.LoginForCode(challenge), verifier);
        status.ShouldEqual(HttpStatusCode.OK);
        return browser;
    }

    static KeyValuePair<string, string>[] Exchange(string subjectToken) =>
    [
        new("grant_type", "urn:ietf:params:oauth:grant-type:token-exchange"),
        new("subject_token", subjectToken),
        new("subject_token_type", "urn:ietf:params:oauth:token-type:jwt"),
        new("resource", IdentityHost.DirectMcp),
        new("scope", "direct:mcp:read"),
        new("tenant", IdentityHost.MemberTenant)
    ];
}

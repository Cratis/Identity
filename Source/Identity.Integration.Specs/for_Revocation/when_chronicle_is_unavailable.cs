// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Integration.for_Revocation;

[Collection<ChronicleOutageCollection>]
public class when_chronicle_is_unavailable(IdentityHost host) : Specification, IClassFixture<IdentityHost>
{
    Browser _browser;
    string _refreshToken;
    HttpStatusCode _revocation;
    HttpStatusCode _refresh;
    JsonElement _response;

    async Task Establish()
    {
        _browser = host.CreateBrowser();
        var (verifier, challenge) = Browser.Pkce();
        var (_, tokens) = await _browser.RedeemCode(await _browser.LoginForCode(challenge), verifier);
        _refreshToken = tokens.GetProperty("refresh_token").GetString();

        // This fixture belongs to this scenario alone; dispose it after the outage rather than reconnecting it for another login.
        await host.StopChronicle();
    }

    async Task Because()
    {
        (_revocation, _) = await _browser.Revoke(_refreshToken);
        (_refresh, _response) = await _browser.Refresh(_refreshToken);
    }

    [Fact] void should_acknowledge_without_chronicle() => _revocation.ShouldEqual(HttpStatusCode.OK);
    [Fact] void should_deny_online_refresh() => _refresh.ShouldEqual(HttpStatusCode.BadRequest);
    [Fact] void should_return_invalid_grant() => _response.GetProperty("error").GetString().ShouldEqual("invalid_grant");
}

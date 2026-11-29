// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Integration.for_Revocation;

[Collection<ChronicleOutageCollection>]
public class when_a_revoked_token_is_introspected_again(IdentityHost host) : Specification, IClassFixture<IdentityHost>
{
    Browser _browser;
    string _accessToken;
    string _refreshToken;
    (HttpStatusCode Status, JsonElement Body) _before;
    (HttpStatusCode Status, JsonElement Body) _after;
    (HttpStatusCode Status, JsonElement Body) _whileUnavailable;
    HttpStatusCode _revocation;

    async Task Establish()
    {
        _browser = host.CreateBrowser();
        var (verifier, challenge) = Browser.Pkce();
        var (_, tokens) = await _browser.RedeemCode(await _browser.LoginForCode(challenge), verifier);
        _accessToken = tokens.GetProperty("access_token").GetString();
        _refreshToken = tokens.GetProperty("refresh_token").GetString();
        _before = await _browser.Introspect(_accessToken);
    }

    async Task Because()
    {
        (_revocation, _) = await _browser.Revoke(_refreshToken);
        _after = await _browser.Introspect(_accessToken);
        await host.StopChronicle();
        _whileUnavailable = await _browser.Introspect(_accessToken);
    }

    [Fact] void should_report_the_token_active_before_revocation() => _before.Body.GetProperty("active").GetBoolean().ShouldBeTrue();
    [Fact] void should_acknowledge_the_revocation() => _revocation.ShouldEqual(HttpStatusCode.OK);
    [Fact] void should_report_the_token_inactive_on_the_next_introspection() => _after.Body.GetProperty("active").GetBoolean().ShouldBeFalse();
    [Fact] void should_not_report_the_token_active_while_the_revocation_source_is_unavailable() => (_whileUnavailable.Status != HttpStatusCode.OK || !_whileUnavailable.Body.GetProperty("active").GetBoolean()).ShouldBeTrue();
}

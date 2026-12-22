// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.WebUtilities;

namespace Cratis.Identity.Integration.for_NativeAccounts.given;

/// <summary>Drives the linked-account HTTP endpoints with an independent browser session.</summary>
internal sealed class LinkedAccountsBrowser : IDisposable
{
    const string Root = "/connect/linked-accounts";
    const string AntiforgeryCookieName = "cratis-identity-antiforgery";
    static readonly Uri _origin = new(IdentityHost.Issuer);

    readonly CookieContainer _cookies = new();
    readonly Browser _browser;

    public LinkedAccountsBrowser(IdentityHost host)
    {
        var client = host.CreateDefaultClient(_origin, new CookieContainerHandler(_cookies));
        var userId = UpstreamUserIds.Next();
        client.DefaultRequestHeaders.Add(FakeUpstream.UserHeader, $"{userId}:linked-accounts-{userId}");
        _browser = new Browser(client, () => IdentityHost.WaitForRecovery(host.Services));
    }

    public async Task<string> SignIn(CancellationToken cancellationToken)
    {
        // The new account belongs to no tenant, so the client is refused. The sign-in itself still starts the session.
        using var refused = await _browser.Authorize(Browser.CliAuthorization(Browser.Pkce().Challenge));
        refused.StatusCode.ShouldEqual(HttpStatusCode.Found);
        var callback = refused.Headers.Location ?? throw new InvalidOperationException("Expected a redirect to the client.");
        callback.GetLeftPart(UriPartial.Path).ShouldEqual(Browser.RedirectUri);
        QueryHelpers.ParseQuery(callback.Query)["error"].ToString().ShouldEqual("access_denied");

        using var mine = await _browser.Client.GetAsync("/api/accounts/mine", cancellationToken);
        mine.StatusCode.ShouldEqual(HttpStatusCode.OK);
        var result = await mine.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        return result.GetProperty("data").GetProperty("id").GetString() ?? throw new InvalidOperationException("The current account did not have an ID.");
    }

    public async Task<string> FetchRequestToken(CancellationToken cancellationToken)
    {
        using var antiforgery = await _browser.Client.GetAsync($"{Root}/antiforgery", cancellationToken);
        antiforgery.StatusCode.ShouldEqual(HttpStatusCode.OK);
        (antiforgery.Headers.CacheControl?.NoStore == true).ShouldBeTrue();
        var result = await antiforgery.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        return result.GetProperty("token").GetString() ?? throw new InvalidOperationException("No request token was issued.");
    }

    public void UseAntiforgeryCookieFrom(LinkedAccountsBrowser browser) => _cookies.Add(_origin, browser.AntiforgeryCookie());

    public bool SharesAntiforgeryCookieWith(LinkedAccountsBrowser browser) =>
        string.Equals(AntiforgeryCookie().Value, browser.AntiforgeryCookie().Value, StringComparison.Ordinal);

    public async Task<HttpResponseMessage> Post(string path, string? requestToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Root}/{path}");
        if (requestToken is not null)
        {
            request.Headers.Add("RequestVerificationToken", requestToken);
        }

        return await _browser.Client.SendAsync(request, cancellationToken);
    }

    public Task<HttpResponseMessage> PostGenericUnlink(Guid link, CancellationToken cancellationToken) =>
        _browser.Client.PostAsJsonAsync("/api/accounts/linking/unlinking/unlink-upstream-key", new { LinkId = link }, cancellationToken);

    public void Dispose() => _browser.Client.Dispose();

    Cookie AntiforgeryCookie() => _cookies.GetCookies(_origin)[AntiforgeryCookieName] ?? throw new InvalidOperationException("No antiforgery cookie was stored.");
}

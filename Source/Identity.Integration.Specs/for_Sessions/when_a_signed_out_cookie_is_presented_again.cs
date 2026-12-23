// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Cratis.Identity.Integration.for_Sessions;

[Collection(IdentityCollection.Name)]
public partial class when_a_signed_out_cookie_is_presented_again(IdentityHost host)
{
    [GeneratedRegex("name=\"__consent_antiforgery\" value=\"(?<token>[^\"]+)\"", RegexOptions.ExplicitCapture, 1000)]
    private static partial Regex AntiforgeryField { get; }

    [Theory]
    [InlineData("/logout")]
    [InlineData("/connect/endsession")]
    public async Task should_require_new_login_for_only_the_revoked_session(string signOutPath)
    {
        var token = TestContext.Current.CancellationToken;
        var parameters = Browser.CliAuthorization(Browser.Pkce().Challenge);
        var authorizePath = $"/connect/authorize{QueryString.Create(parameters)}";
        using var browser = host.CreateBrowser().Client;
        using var otherBrowser = host.CreateBrowser().Client;
        using var login = await browser.GetAsync(authorizePath, token);
        var cookie = SessionCookie(login);
        using var otherLogin = await otherBrowser.GetAsync(authorizePath, token);
        var otherCookie = SessionCookie(otherLogin);
        otherCookie.ShouldNotEqual(cookie);

        using var confirmation = await browser.GetAsync(signOutPath, token);
        confirmation.StatusCode.ShouldEqual(HttpStatusCode.OK);
        var antiforgery = AntiforgeryField.Match(await confirmation.Content.ReadAsStringAsync(token)).Groups["token"].Value;
        antiforgery.ShouldNotBeEmpty();
        using var body = new FormUrlEncodedContent([new("__consent_antiforgery", WebUtility.HtmlDecode(antiforgery))]);
        using var completed = await browser.PostAsync(signOutPath, body, token);
        completed.StatusCode.ShouldEqual(HttpStatusCode.OK);

        using var replay = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false, BaseAddress = new(IdentityHost.Issuer) });
        replay.DefaultRequestHeaders.Add(FakeUpstream.UserHeader, FakeUpstream.DefaultUser);
        var silentPath = $"{authorizePath}&prompt=none";
        (await AuthorizationError(replay, silentPath, cookie, token)).ShouldEqual("login_required");
        (await AuthorizationError(replay, silentPath, otherCookie, token)).ShouldNotEqual("login_required");
    }

    static string SessionCookie(HttpResponseMessage response)
    {
        var cookie = response.Headers.GetValues("Set-Cookie").Select(value => SetCookieHeaderValue.Parse(value)).Single(value => value.Name == "cratis-identity-session");
        return $"{cookie.Name}={cookie.Value}";
    }

    static async Task<string> AuthorizationError(HttpClient client, string path, string cookie, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", cookie);
        using var response = await client.SendAsync(request, cancellationToken);
        response.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
        return QueryHelpers.ParseQuery(new Uri(client.BaseAddress, response.Headers.Location).Query)["error"].ToString();
    }
}

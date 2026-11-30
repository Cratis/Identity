// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Accounts;
using Cratis.Identity.Authorization;
using Cratis.Identity.given;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Cratis.Identity.for_IdentityWebApplicationExtensions;

public class when_completing_local_sign_out : given.an_identity_host
{
    const string Subject = "7d9d5c9e-0000-4000-8000-000000000001";
    const string SessionId = "current-browser";
    const string OtherSession = "other-browser";

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, true)]
    async Task should_require_confirmed_revocation_only_for_a_presented_session(bool anonymous, bool unavailable, bool alreadyRevoked, bool succeeds)
    {
        var token = TestContext.Current.CancellationToken;
        var sessions = new BrowserSessions { Unavailable = unavailable };
        var revokedAt = alreadyRevoked ? DateTimeOffset.UnixEpoch : (DateTimeOffset?)null;
        await sessions.Record(new(SessionId, Subject, Guid.NewGuid(), DateTimeOffset.UnixEpoch, revokedAt), token);
        await sessions.Record(new(OtherSession, Subject, Guid.NewGuid(), DateTimeOffset.UnixEpoch), token);
        var authentication = AuthenticationFor(anonymous);
        await using var app = BuildHost(sessions, authentication);

        var page = await Request(app, "/logout");
        page.Response.StatusCode.ShouldEqual(StatusCodes.Status200OK);
        (await sessions.Find(SessionId, token))!.RevokedAt.ShouldEqual(revokedAt);

        var response = await Request(app, "/logout", "POST");
        response.Response.StatusCode.ShouldEqual(succeeds ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        authentication.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IAuthenticationService.SignOutAsync)).ShouldEqual(succeeds ? 1 : 0);
        (await sessions.Find(SessionId, token))!.RevokedAt.HasValue.ShouldEqual(succeeds && !anonymous);
        (await sessions.Find(OtherSession, token))!.RevokedAt.ShouldBeNull();
    }

    static IAuthenticationService AuthenticationFor(bool anonymous)
    {
        var authentication = Substitute.For<IAuthenticationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new("sub", Subject), new("sid", SessionId)], "test"));
        authentication.AuthenticateAsync(Arg.Any<HttpContext>(), IdentitySchemes.Session).Returns(anonymous
            ? AuthenticateResult.NoResult()
            : AuthenticateResult.Success(new(principal, IdentitySchemes.Session)));
        return authentication;
    }

    static WebApplication BuildHost(BrowserSessions sessions, IAuthenticationService authentication)
    {
        var builder = CreateBuilder();
        builder.AddCratisIdentity();
        var antiforgery = Substitute.For<IAntiforgery>();
        antiforgery.GetAndStoreTokens(Arg.Any<HttpContext>()).Returns(new AntiforgeryTokenSet("form-token", "cookie-token", "token", "X-CSRF"));
        antiforgery.IsRequestValidAsync(Arg.Any<HttpContext>()).Returns(true);
        builder.Services.AddSingleton(antiforgery);
        builder.Services.AddSingleton(authentication);
        builder.Services.AddSingleton<IBrowserSessionStore>(sessions);
        builder.Services.AddSingleton(Substitute.For<IAuthenticationSchemeProvider>());
        var app = builder.Build();
        app.UseCratisIdentity();
        app.MapCratisIdentity(options => options.MapSignOut = true);
        app.Run(context => context.GetEndpoint().RequestDelegate(context));
        return app;
    }
}

// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Cratis.Arc.Identity;
using Cratis.Identity.Authorization;
using Cratis.Identity.Configuration;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_ProxyLoginHandler.given;

public class a_proxy_login : Specification
{
    protected DefaultHttpContext _context;
    protected IAuthenticationService _authentication;
    private protected IAccountSignIn _accounts;
    private protected ProxyLoginHandler _handler;

    void Establish()
    {
        _authentication = Substitute.For<IAuthenticationService>();
        _accounts = Substitute.For<IAccountSignIn>();
        _context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(_authentication).BuildServiceProvider()
        };
        var scheme = new AuthenticationScheme(ProxyLoginHandler.SchemeName, ProxyLoginHandler.SchemeName, typeof(ProxyLoginHandler));
        var options = Substitute.For<IOptionsMonitor<AuthenticationSchemeOptions>>();
        options.Get(Arg.Any<string>()).Returns(new AuthenticationSchemeOptions());
        var identity = Options.Create(new IdentityOptions { ProxyLogin = new() { Enabled = true } });
        _handler = new ProxyLoginHandler(options, NullLoggerFactory.Instance, UrlEncoder.Default, _accounts, identity, TimeProvider.System);
        _handler.InitializeAsync(scheme, _context).GetAwaiter().GetResult();
    }

    protected static AuthenticateResult Verified(string provider, string subject)
    {
        var authenticatedAt = DateTimeOffset.UtcNow.AddMinutes(-1).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var identity = new ClaimsIdentity("MicrosoftIdentityPlatform");
        identity.AddClaim(new Claim(MicrosoftIdentityPlatformClaims.IdentityProvider, provider));
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject));
        identity.AddClaim(new Claim(ClaimTypes.Name, "Synthetic Person"));
        identity.AddClaim(new Claim(ProxyIdentity.AuthenticationTimeClaim, authenticatedAt));
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), MicrosoftIDentityPlatformAuthHandler.SchemeName));
    }

    protected void ForwardedIdentityIs(AuthenticateResult result) =>
        _authentication.AuthenticateAsync(_context, MicrosoftIDentityPlatformAuthHandler.SchemeName).Returns(result);

    protected Task Challenge(string returnUrl = "/connect/authorize?client_id=x") =>
        _handler.ChallengeAsync(new AuthenticationProperties { RedirectUri = returnUrl });

    protected bool SignedInToTheSession() => _authentication.ReceivedCalls().Any(call =>
        call.GetMethodInfo().Name == nameof(IAuthenticationService.SignInAsync) && call.GetArguments()[1] is string scheme && scheme == IdentitySchemes.Session);
}

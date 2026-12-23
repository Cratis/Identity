// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Encodings.Web;
using Cratis.Arc.Identity;
using Cratis.Identity.Accounts;
using Cratis.Identity.Authorization;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Upstream;

/// <summary>
/// Signs a person in from the identity a trusted AuthProxy forwarded, instead of sending them to an upstream provider.
/// </summary>
/// <remarks>
/// A challenge here means Identity has no session for the request. The handler asks Arc for the forwarded identity, which is
/// only established after the signature, the binding to the request and the replay check have passed, signs the account in and
/// returns the person to the authorization request. A request without a verified forwarded identity is refused and gets no session.
/// </remarks>
/// <param name="options">The <see cref="AuthenticationSchemeOptions"/> monitor.</param>
/// <param name="loggerFactory">The <see cref="ILoggerFactory"/>.</param>
/// <param name="encoder">The <see cref="UrlEncoder"/>.</param>
/// <param name="accounts">The <see cref="IAccountSignIn"/>.</param>
/// <param name="identity">The <see cref="IOptions{TOptions}"/> of <see cref="IdentityOptions"/>.</param>
/// <param name="timeProvider">The <see cref="TimeProvider"/>.</param>
/// <param name="sessions">The optional <see cref="IBrowserSessionStore"/>.</param>
internal sealed class ProxyLoginHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    IAccountSignIn accounts,
    IOptions<IdentityOptions> identity,
    TimeProvider timeProvider,
    IBrowserSessionStore? sessions = null) : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    /// <summary>
    /// The scheme the proxy login is registered under.
    /// </summary>
    public const string SchemeName = "ProxyLogin";

    readonly ILogger _logger = loggerFactory.CreateLogger<ProxyLoginHandler>();

    /// <summary>
    /// Gets the forwarded identity Arc verified for the request, or nothing when the request carries none that passed verification.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <returns>The verified principal, or null.</returns>
    public static async Task<System.Security.Claims.ClaimsPrincipal?> Forwarded(HttpContext context)
    {
        var result = await context.AuthenticateAsync(MicrosoftIDentityPlatformAuthHandler.SchemeName);
        return result.Succeeded && result.Principal?.Identity?.IsAuthenticated == true ? result.Principal : null;
    }

    /// <inheritdoc/>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());

    /// <inheritdoc/>
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var forwarded = await Forwarded(Context);
        if (forwarded is null)
        {
            _logger.NoVerifiedIdentity();
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        VerifiedAuthentication authentication;
        Account account;
        try
        {
            ObservedProfile profile;
            (authentication, profile) = ProxyIdentity.From(forwarded, identity.Value.ProxyLogin, timeProvider, FactId.New());
            account = await accounts.SignIn(authentication, profile, Context.RequestAborted);
        }
        catch (AccountOperationRefused refused)
        {
            _logger.Refused(refused.Message);
            Response.StatusCode = refused.Message == "temporarily_unavailable" ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status403Forbidden;
            return;
        }

        var link = AuthenticatingLink.Find(account, authentication);
        var principal = SessionPrincipal.For(account, SchemeName, authentication.AuthTime, link);
        if (link is { } linkId && sessions is not null)
        {
            await sessions.Record(new BrowserSession(SessionPrincipal.SessionId(principal)!, account.Id.Value, linkId, authentication.AuthTime), Context.RequestAborted);
        }

        await Context.SignInAsync(IdentitySchemes.Session, principal);
        Response.Redirect(LocalReturn(properties.RedirectUri));
    }

    /// <summary>
    /// Gets the address to return to: the authorization request Identity itself built. Anything that is not a plain local path is not followed.
    /// </summary>
    /// <param name="returnUrl">The requested return address.</param>
    /// <returns>The local path, or the root.</returns>
    static string LocalReturn(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && returnUrl[0] == '/' && (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\')) ? returnUrl : "/";
}

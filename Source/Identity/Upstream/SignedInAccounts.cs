// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Authorization;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.Upstream;

/// <summary>
/// Resolves the account signed in to the Identity site, and sends the browser to upstream login when there is none.
/// </summary>
/// <param name="accounts">The active-account reader.</param>
/// <param name="upstream">The <see cref="UpstreamLoginOptions"/>.</param>
/// <param name="time">The clock used to evaluate the requested maximum authentication age, or the system clock when omitted.</param>
/// <param name="identity">The optional <see cref="IdentityOptions"/>, which say whether the login is taken from AuthProxy.</param>
internal class SignedInAccounts(IAccountReader accounts, IOptions<UpstreamLoginOptions> upstream, TimeProvider? time = null, IOptions<IdentityOptions>? identity = null)
{
    /// <summary>
    /// Finds the account signed in to the Identity site for an authorization request.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <param name="request">The <see cref="OpenIddictRequest"/>.</param>
    /// <returns>The <see cref="Account"/> with its upstream authentication time, or <see langword="null"/> when the user must sign in (again), including a session without an authentication time.</returns>
    public async Task<SignedInAccount?> Find(HttpContext context, OpenIddictRequest request)
    {
        var session = await context.AuthenticateAsync(IdentitySchemes.Session);
        if (!session.Succeeded || request.HasPromptValue(PromptValues.Login))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(SessionPrincipal.SessionId(session.Principal)))
        {
            return null;
        }

        var accountId = SessionPrincipal.AccountId(session.Principal);
        var authTime = SessionPrincipal.AuthTime(session.Principal);
        if (authTime is null || !TryGetReusableSubject(request, authTime.Value, accountId, out var subject))
        {
            return null;
        }

        var account = await accounts.FindActive(subject!, context.RequestAborted);
        if (account is not null && !await IsTheForwardedPerson(context, account))
        {
            return null;
        }

        return account is null ? null : new SignedInAccount(account, authTime.Value, SessionPrincipal.SessionId(session.Principal), AuthenticatingLink.Of(session.Principal));
    }

    /// <summary>
    /// Sends the browser to upstream login, returning to the same authorization request afterwards.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <returns>The <see cref="IResult"/>.</returns>
    public IResult Challenge(HttpContext context)
    {
        var parameters = AuthorizationParameters.AfterLogin(AuthorizationParameters.From(context.Request))
            .Select(_ => new KeyValuePair<string, string?>(_.Key, _.Value));
        var returnUrl = $"{context.Request.PathBase}{context.Request.Path}{QueryString.Create(parameters)}";
        return Results.Challenge(new AuthenticationProperties { RedirectUri = returnUrl }, [upstream.Value.Scheme]);
    }

    /// <summary>
    /// With the login taken from AuthProxy, a session belongs to the person AuthProxy forwarded. When the forwarded identity is
    /// another person's, or is not verified, the session is not reused and the challenge signs the forwarded person in.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <param name="account">The account the session belongs to.</param>
    /// <returns>True when the session may be reused.</returns>
    async Task<bool> IsTheForwardedPerson(HttpContext context, Account account)
    {
        var proxy = identity?.Value.ProxyLogin;
        if (proxy is not { Enabled: true })
        {
            return true;
        }

        if (await ProxyLoginHandler.Forwarded(context) is not { } forwarded)
        {
            return false;
        }

        try
        {
            var (issuer, subject) = ProxyIdentity.Identify(forwarded, proxy);
            return account.LinkedUpstreamKeys.Any(key => key.IdpIssuer == issuer && key.IdpSub == subject);
        }
        catch (AccountOperationRefused)
        {
            return false;
        }
    }

    bool TryGetReusableSubject(OpenIddictRequest request, DateTimeOffset authTime, string? accountId, out AccountSubject? subject)
    {
        subject = null;
        return !RequiresReauthentication(request, authTime) && AccountSubject.TryParse(accountId, out subject);
    }

    bool RequiresReauthentication(OpenIddictRequest request, DateTimeOffset authTime)
    {
        if (request.MaxAge is not { } maximum) return false;

        var now = (time ?? TimeProvider.System).GetUtcNow();
        return maximum == 0 || authTime > now || (now - authTime).TotalSeconds > maximum;
    }
}

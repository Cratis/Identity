// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Authorization;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Realm;
using Cratis.Identity.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Cratis.Identity.Accounts;

/// <summary>
/// Decides whether a session cookie principal may still be used. Fails closed: a cookie without a session identifier or
/// link, without a standing record, or whose link is no longer one of the account's links is refused, and so is any
/// failure to find out.
/// </summary>
/// <param name="scopes">The factory for realm-bound session and account readers.</param>
internal class BrowserSessionValidator(IServiceScopeFactory scopes)
{
    enum Validation
    {
        Invalid = 0,
        Valid = 1,
        Unavailable = 2
    }

    /// <summary>Checks a session cookie principal.</summary>
    /// <param name="principal">The principal read from the cookie.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <returns>Whether the session may be used.</returns>
    public async Task<bool> IsValid(ClaimsPrincipal principal, CancellationToken cancellationToken) =>
        await Check(principal, cancellationToken) == Validation.Valid;

    /// <summary>Applies server-side validation to the local cookie without erasing a pending sign-out.</summary>
    /// <param name="context">The local cookie validation context.</param>
    /// <returns>The completion task.</returns>
    internal static async Task ValidateCookie(CookieValidatePrincipalContext context)
    {
        var http = context.HttpContext;
        var validator = http.RequestServices.GetRequiredService<BrowserSessionValidator>();
        var principal = context.Principal;
        var validation = principal is null ? Validation.Invalid : await validator.Check(principal, http.RequestAborted);
        if (validation == Validation.Valid)
        {
            return;
        }

        context.RejectPrincipal();
        if (BrowserSignOut.DefersCookieRemoval(http))
        {
            http.Features.Set(new RejectedBrowserCookie(principal, validation == Validation.Unavailable));
        }
        else if (validation != Validation.Unavailable)
        {
            await http.SignOutAsync(IdentitySchemes.Session);
        }
    }

    static bool Stands(BrowserSession? session, Guid link, AccountSubject subject) =>
        session is { RevokedAt: null } && session.LinkId == link && session.Subject == subject.Value;

    static async Task<bool> IsLinked(IAccountReader accounts, AccountSubject subject, Guid link, CancellationToken cancellationToken)
    {
        var account = await accounts.FindActive(subject, cancellationToken);
        return account is not null && AuthenticatingLink.IsCurrent(account, link);
    }

    async Task<Validation> Check(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var sessionId = SessionPrincipal.SessionId(principal);
        var link = AuthenticatingLink.Of(principal);
        if (string.IsNullOrWhiteSpace(sessionId) || link is null || !AccountSubject.TryParse(SessionPrincipal.AccountId(principal), out var subject))
        {
            return Validation.Invalid;
        }

        try
        {
            using var realm = IdentityRealmScope.Begin();
            await using var child = scopes.CreateAsyncScope();
            var sessions = child.ServiceProvider.GetRequiredService<IBrowserSessionStore>();
            var session = await sessions.Find(sessionId, cancellationToken);
            var valid = Stands(session, link.Value, subject!) &&
                await IsLinked(child.ServiceProvider.GetRequiredService<IAccountReader>(), subject!, session!.LinkId, cancellationToken);
            return valid ? Validation.Valid : Validation.Invalid;
        }
        catch (Exception)
        {
            return Validation.Unavailable;
        }
    }
}

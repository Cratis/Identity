// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Accounts;
using Cratis.Identity.Authorization;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Realm;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Sessions;

/// <summary>Completes browser sign-out without affecting grants or other sessions.</summary>
internal static class BrowserSignOut
{
    /// <summary>Gets endpoint metadata that defers clearing a rejected cookie until confirmed sign-out.</summary>
    internal static object EndpointMetadata { get; } = new();

    /// <summary>Determines whether the endpoint owns cookie removal.</summary>
    /// <param name="context">The routed request.</param>
    /// <returns>Whether the endpoint completes sign-out.</returns>
    internal static bool DefersCookieRemoval(HttpContext context) =>
        context.GetEndpoint()?.Metadata.Contains(EndpointMetadata) == true;

    /// <summary>Revokes the presented local session before expiring its cookie.</summary>
    /// <param name="context">The confirmed sign-out request.</param>
    /// <param name="success">The response after sign-out completes.</param>
    /// <returns>The success response or a refusal when revocation could not be confirmed.</returns>
    internal static async Task<IResult> Complete(HttpContext context, IResult success)
    {
        context.Response.Headers.CacheControl = "no-store";
        var cookie = await context.AuthenticateAsync(IdentitySchemes.Session);
        var rejected = context.Features.Get<RejectedBrowserCookie>();
        if (rejected is { Unavailable: true })
        {
            return Unavailable();
        }

        if (!await Revoke(context, cookie.Principal ?? rejected?.Principal))
        {
            return Unavailable();
        }

        await context.SignOutAsync(IdentitySchemes.Session);
        return success;
    }

    static bool HasSessionCookie(HttpContext context)
    {
        var options = context.RequestServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(IdentitySchemes.Session);
        return options.Cookie.Name is { } name && context.Request.Cookies.ContainsKey(name);
    }

    static Pages.PageResult Unavailable() => Pages.PageResult.Error("Sign-out could not be completed. Please try again.", StatusCodes.Status503ServiceUnavailable);

    static async Task<bool> Revoke(HttpContext context, ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return !HasSessionCookie(context);
        }

        if (SessionPrincipal.SessionId(principal) is not { Length: > 0 } sessionId)
        {
            return true;
        }

        if (!AccountSubject.TryParse(SessionPrincipal.AccountId(principal), out var subject))
        {
            return false;
        }

        try
        {
            using var realm = IdentityRealmScope.Begin();
            await using var scope = context.RequestServices.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IBrowserSessionStore>().Revoke(sessionId, subject!.Value, context.RequestAborted);
            return true;
        }
        catch (Exception) when (!context.RequestAborted.IsCancellationRequested)
        {
            return false;
        }
    }
}

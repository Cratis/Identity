// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Accounts.Linking;

/// <summary>Serves session-bound linked-account actions for same-origin browser clients.</summary>
internal static class LinkedAccountEndpoints
{
    /// <summary>Maps linked-account routes with manual antiforgery validation on mutations.</summary>
    /// <param name="endpoints">The host routes.</param>
    internal static void Map(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/connect/linked-accounts");
        group.MapGet("/antiforgery", GetAntiforgery);
        group.MapGet("/reauthenticate", Reauthenticate);
        group.MapPost("/{linkId:guid}/unlink", Unlink).DisableAntiforgery();
        group.MapPost("/proposals/{proposalId:guid}/reject", Reject).DisableAntiforgery();
        group.MapPost("/proposals/{proposalId:guid}/confirm", Confirm).DisableAntiforgery();
    }

    /// <summary>Issues a request token bound to the signed-in account.</summary>
    /// <param name="context">The current request.</param>
    /// <param name="antiforgery">The antiforgery service issuing the token.</param>
    /// <returns>The request token, or a refusal when no account is signed in.</returns>
    internal static async Task<IResult> GetAntiforgery(HttpContext context, IAntiforgery antiforgery)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (await SessionPrincipal.Authenticate(context) is not { } session)
        {
            return Error(StatusCodes.Status401Unauthorized, "authentication_required");
        }

        context.User = session;
        var token = antiforgery.GetAndStoreTokens(context);
        context.Response.Headers.CacheControl = "no-store";
        return Results.Json(new { token = token.RequestToken });
    }

    /// <summary>Starts a new upstream sign-in and returns to a local path.</summary>
    /// <param name="context">The current request.</param>
    /// <param name="returnUrl">The local path to return to.</param>
    /// <param name="upstream">The configured upstream login.</param>
    /// <returns>The upstream challenge, or a refusal.</returns>
    internal static async Task<IResult> Reauthenticate(HttpContext context, string? returnUrl, IOptions<UpstreamLoginOptions> upstream)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (await SessionPrincipal.Authenticate(context) is null)
        {
            return Error(StatusCodes.Status401Unauthorized, "authentication_required");
        }

        if (!IsSafeReturnUrl(returnUrl))
        {
            return Error(StatusCodes.Status400BadRequest, "invalid_request");
        }

        return Results.Challenge(new AuthenticationProperties { RedirectUri = returnUrl }, [upstream.Value.Scheme]);
    }

    /// <summary>Removes a confirmed key from the signed-in account.</summary>
    /// <param name="context">The current request.</param>
    /// <param name="linkId">The confirmed link.</param>
    /// <param name="links">The guarded account linking operations.</param>
    /// <param name="antiforgery">The antiforgery service validating the request token.</param>
    /// <returns>No content on success, or a refusal.</returns>
    internal static Task<IResult> Unlink(HttpContext context, Guid linkId, AccountLinking links, IAntiforgery antiforgery) =>
        Change(context, antiforgery, (session, cancellation) => links.Unlink(session, linkId, cancellation));

    /// <summary>Rejects a pending proposal for the signed-in account.</summary>
    /// <param name="context">The current request.</param>
    /// <param name="proposalId">The pending proposal.</param>
    /// <param name="links">The guarded account linking operations.</param>
    /// <param name="antiforgery">The antiforgery service validating the request token.</param>
    /// <returns>No content on success, or a refusal.</returns>
    internal static Task<IResult> Reject(HttpContext context, Guid proposalId, AccountLinking links, IAntiforgery antiforgery) =>
        Change(context, antiforgery, (session, cancellation) => links.Reject(session, proposalId, cancellation));

    /// <summary>Refuses confirmation until fresh upstream proof can be obtained.</summary>
    /// <param name="context">The current request.</param>
    /// <param name="proposalId">The pending proposal.</param>
    /// <param name="links">The guarded account linking operations.</param>
    /// <param name="antiforgery">The antiforgery service validating the request token.</param>
    /// <returns>A refusal, because no fresh proof is available to pass on.</returns>
    internal static Task<IResult> Confirm(HttpContext context, Guid proposalId, AccountLinking links, IAntiforgery antiforgery) =>
        Change(context, antiforgery, (session, cancellation) => links.Confirm(session, proposalId, null, cancellation));

    static bool IsSafeReturnUrl(string? url)
    {
        if (url is null || !IsRootRelative(url))
        {
            return false;
        }

        var suffix = url.AsSpan().IndexOfAny('?', '#');
        var path = suffix < 0 ? url : url[..suffix];
        return IsSafePath(path) && IsSafePath(Uri.UnescapeDataString(path));
    }

    static bool IsRootRelative(string url) =>
        url.StartsWith('/') && RedirectHttpResult.IsLocalUrl(url) && !url.Any(char.IsControl);

    static bool IsSafePath(string path) =>
        !path.Contains("//", StringComparison.Ordinal) && !path.Contains('\\') && !path.Any(char.IsControl);

    static async Task<IResult> Change(HttpContext context, IAntiforgery antiforgery, Func<ClaimsPrincipal, CancellationToken, Task> run)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (await SessionPrincipal.Authenticate(context) is not { } session)
        {
            return Error(StatusCodes.Status401Unauthorized, "authentication_required");
        }

        context.User = session;
        if (!await antiforgery.IsRequestValidAsync(context))
        {
            return Error(StatusCodes.Status400BadRequest, "invalid_request");
        }

        try
        {
            await run(session, context.RequestAborted);
            return Results.NoContent();
        }
        catch (AccountOperationRefused refusal)
        {
            return Refusal(refusal.Message);
        }
    }

    static IResult Refusal(string reason) => reason switch
    {
        "existing_account_proof_required" => Error(StatusCodes.Status401Unauthorized, "authentication_required"),
        "fresh_existing_account_proof_required" => Error(StatusCodes.Status403Forbidden, "reauthentication_required"),
        "fresh_session_bound_upstream_proof_required" or "fresh_post_hold_proof_required" => Error(StatusCodes.Status403Forbidden, "fresh_proof_required"),
        "account_concurrency_conflict" => Error(StatusCodes.Status409Conflict, "conflict"),
        "temporarily_unavailable" => Error(StatusCodes.Status503ServiceUnavailable, "temporarily_unavailable"),
        _ => Error(StatusCodes.Status404NotFound, "link_not_available")
    };

    static IResult Error(int status, string code) => Results.Json(new { error = code }, statusCode: status);
}

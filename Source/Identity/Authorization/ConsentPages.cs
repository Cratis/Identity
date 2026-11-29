// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Pages;
using Microsoft.AspNetCore.Antiforgery;

namespace Cratis.Identity.Authorization;

/// <summary>
/// Serves the consent page and validates its submissions.
/// </summary>
/// <param name="antiforgery">The <see cref="IAntiforgery"/>.</param>
internal class ConsentPages(IAntiforgery antiforgery)
{
    /// <summary>
    /// Renders the consent page for a request.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <param name="consent">The <see cref="Consent"/> to render.</param>
    /// <returns>The <see cref="IResult"/>.</returns>
    public IResult Render(HttpContext context, Consent consent)
    {
        var tokens = antiforgery.GetAndStoreTokens(context);
        var headers = context.Response.Headers;
        headers.CacheControl = "no-store";

        // form-action must allow the redirect URI too: browsers apply it to the redirect that follows the post.
        var redirectOrigin = consent.RedirectUri.GetLeftPart(UriPartial.Authority);
        headers.ContentSecurityPolicy =
            $"default-src 'none'; form-action 'self' {redirectOrigin}; frame-ancestors 'none'; base-uri 'none'";

        var clientName = ConsentPage.ClientName(consent);
        return new PageResult(
            PageScreens.Consent,
            $"Authorize {clientName} - Cratis",
            ConsentPage.Render(consent, tokens.RequestToken!),
            new Dictionary<string, string> { ["clientName"] = clientName, ["clientId"] = consent.ClientId, ["redirect"] = ConsentPage.DescribeRedirect(consent.RedirectUri) });
    }

    /// <summary>Renders identity-only consent without resource or tenant fields.</summary>
    /// <param name="context">The HTTP request context.</param>
    /// <param name="consent">The identity-only consent.</param>
    /// <returns>The encoded consent page.</returns>
    public IResult Render(HttpContext context, IdentityConsent consent)
    {
        var tokens = antiforgery.GetAndStoreTokens(context);
        context.Response.Headers.CacheControl = "no-store";
        var redirectOrigin = consent.RedirectUri.GetLeftPart(UriPartial.Authority);
        context.Response.Headers.ContentSecurityPolicy =
            $"default-src 'none'; form-action 'self' {redirectOrigin}; frame-ancestors 'none'; base-uri 'none'";
        return new PageResult(
            PageScreens.IdentityConsent,
            "Authorize sign-in - Cratis",
            IdentityConsentPage.Render(consent, tokens.RequestToken!),
            new Dictionary<string, string> { ["clientName"] = consent.ClientName, ["redirect"] = consent.RedirectUri.Authority });
    }

    /// <summary>
    /// Validates that a consent submission came from a consent page Identity served to the same browser session.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <returns><see langword="true"/> if the submission is valid.</returns>
    public Task<bool> IsValidSubmission(HttpContext context) => antiforgery.IsRequestValidAsync(context);
}

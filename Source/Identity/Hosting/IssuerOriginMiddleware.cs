// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Configuration;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Hosting;

/// <summary>
/// Makes every request carry the origin of the configured issuer, so the addresses Identity builds from a request (the endpoints in its metadata, a redirect)
/// name the public address and never the address a proxy used to reach it.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="options">The Identity options.</param>
internal sealed class IssuerOriginMiddleware(RequestDelegate next, IOptions<IdentityOptions> options)
{
    readonly Uri? _issuer = Uri.TryCreate(options.Value.Issuer, UriKind.Absolute, out var issuer) && issuer.Scheme == Uri.UriSchemeHttps ? issuer : null;

    /// <summary>Sets the scheme and the host of the request from the issuer.</summary>
    /// <param name="context">The request.</param>
    /// <returns>A task that completes when the rest of the pipeline has run.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        if (_issuer is not null)
        {
            context.Request.Scheme = _issuer.Scheme;
            context.Request.Host = HostString.FromUriComponent(_issuer.Authority);
        }

        return next(context);
    }
}

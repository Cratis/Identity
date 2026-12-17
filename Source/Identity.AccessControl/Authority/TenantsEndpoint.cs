// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.AccessControl.Configuration;
using Microsoft.AspNetCore.Authentication;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// The endpoint a proxy asks for the tenants the signed-in person may choose from, in the shape its selection flow reads:
/// an array of <c language="text">{ "id": "...", "name": "..." }</c>. It is verified like the role authority.
/// </summary>
public static class TenantsEndpoint
{
    /// <summary>
    /// The route of the endpoint.
    /// </summary>
    public const string Route = "/.cratis/access/{product}/tenants";

    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Handles a request for the tenants a person may enter.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <param name="product">The product, from the route.</param>
    /// <returns>The result.</returns>
    public static async Task<IResult> Handle(HttpContext context, string product)
    {
        var options = context.RequestServices.GetRequiredService<IOptionsMonitor<AccessControlOptions>>().CurrentValue;
        if (!Guid.TryParse(product, out var productId) || options.For(productId) is not { } configured)
        {
            return Results.NotFound();
        }

        var authentication = await context.AuthenticateAsync(AccessAuthorityEndpoint.Scheme);
        var caller = authentication.Succeeded && authentication.Principal is { } principal ? AccessCallers.From(principal, context.Request.Headers) : null;
        if (caller?.IsMachine != false)
        {
            return Results.Unauthorized();
        }

        var tenants = await context.RequestServices.GetRequiredService<TenantsAuthority>().TenantsFor(configured, caller.Member, context.RequestAborted);
        return Results.Json(tenants, _json);
    }
}

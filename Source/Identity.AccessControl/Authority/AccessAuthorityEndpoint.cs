// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.AccessControl.Configuration;
using Microsoft.AspNetCore.Authentication;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// The role authority endpoint, <c language="text">GET /.cratis/access/{product}/me</c>: the roles a caller holds in a
/// product, for AuthProxy to union with the roles of the identity provider.
/// </summary>
public static class AccessAuthorityEndpoint
{
    /// <summary>
    /// The route of the endpoint.
    /// </summary>
    public const string Route = "/.cratis/access/{product}/me";

    /// <summary>
    /// The authentication scheme that verifies the forwarded identity of the endpoint's callers.
    /// </summary>
    public const string Scheme = "Cratis.Identity.AccessControl";

    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Answers a request.
    /// </summary>
    /// <param name="context">The request.</param>
    /// <param name="product">The product, from the route.</param>
    /// <returns>The result.</returns>
    public static async Task<IResult> Handle(HttpContext context, string product)
    {
        var options = context.RequestServices.GetRequiredService<IOptionsMonitor<AccessControlOptions>>().CurrentValue;
        if (!Guid.TryParse(product, out var productId) || options.For(productId) is not { } configured)
        {
            return Results.NotFound();
        }

        var authentication = await context.AuthenticateAsync(Scheme);
        var caller = authentication.Succeeded && authentication.Principal is { } principal ? AccessCallers.From(principal, context.Request.Headers) : null;
        if (caller is null)
        {
            return Results.Json(new AccessAuthorityResponse(false, true, [], new Dictionary<string, object>()), _json);
        }

        var authority = context.RequestServices.GetRequiredService<RoleAuthority>();
        var roles = await authority.RolesFor(configured, caller, context.RequestAborted);
        return Results.Json(new AccessAuthorityResponse(true, true, [.. roles.Select(role => role.Value)], new Dictionary<string, object>()), _json);
    }
}

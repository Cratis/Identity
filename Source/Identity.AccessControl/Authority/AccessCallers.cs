// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Arc.Identity;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Reads the caller the role authority answers for from a verified principal and the headers AuthProxy forwards.
/// </summary>
public static class AccessCallers
{
    /// <summary>
    /// The header naming the tenant of the request.
    /// </summary>
    public const string TenantHeader = "Tenant-ID";

    /// <summary>
    /// The legacy header naming the tenant of the request.
    /// </summary>
    public const string LegacyTenantHeader = "x-cratis-tenant-id";

    /// <summary>
    /// The header naming the client id of a bearer caller.
    /// </summary>
    public const string ClientIdHeader = "x-cratis-client-id";

    /// <summary>
    /// The header naming the identity provider of the forwarded principal.
    /// </summary>
    public const string IdentityProviderHeader = "x-ms-client-principal-idp";

    /// <summary>
    /// Reads the caller.
    /// </summary>
    /// <param name="principal">The verified principal: the represented person when someone acts on their behalf.</param>
    /// <param name="headers">The headers of the request.</param>
    /// <returns>The caller, or <see langword="null"/> when the principal names no subject.</returns>
    /// <remarks>
    /// A caller is a machine client when the request names a client id and the subject is that client or absent: a token
    /// issued to a client for itself. A person who calls through a client is a person; the client adds nothing.
    /// </remarks>
    public static AccessCaller? From(ClaimsPrincipal principal, IHeaderDictionary headers)
    {
        var identity = principal.Identities.FirstOrDefault(candidate => candidate.IsAuthenticated);
        if (identity is null)
        {
            return null;
        }

        var subject = identity.FindFirst("sub")?.Value ?? identity.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var client = First(headers, ClientIdHeader);
        if (string.IsNullOrWhiteSpace(subject) && string.IsNullOrWhiteSpace(client))
        {
            return null;
        }

        var provider = identity.FindFirst(MicrosoftIdentityPlatformClaims.IdentityProvider)?.Value;
        if (string.IsNullOrWhiteSpace(provider))
        {
            provider = First(headers, IdentityProviderHeader);
        }

        var isMachine = !string.IsNullOrWhiteSpace(client) && (string.IsNullOrWhiteSpace(subject) || string.Equals(subject, client, StringComparison.Ordinal));
        var tenant = First(headers, TenantHeader);
        if (string.IsNullOrWhiteSpace(tenant))
        {
            tenant = First(headers, LegacyTenantHeader);
        }

        return new(
            new(provider ?? string.Empty, subject),
            string.IsNullOrWhiteSpace(tenant) ? TenantId.NotSet : new TenantId(tenant.Trim()),
            isMachine ? new ClientId(client!.Trim()) : ClientId.NotSet);
    }

    static string? First(IHeaderDictionary headers, string name) =>
        headers.TryGetValue(name, out var values) ? values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) : null;
}

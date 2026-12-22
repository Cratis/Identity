// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Configuration;
using Cratis.Identity.Resources;

namespace Cratis.Identity.Clients.MetadataDocuments;

/// <summary>Scopes the metadata document localhost exception to named clients and resource servers.</summary>
internal static class LocalhostLoopback
{
    /// <summary>Checks whether both allowlists are populated.</summary>
    /// <param name="options">The issuer policy.</param>
    /// <returns>Whether the exception is scoped.</returns>
    public static bool IsScoped(ClientIdMetadataOptions options) =>
        options.LocalhostLoopbackClientIds.Count > 0 && options.LocalhostLoopbackResources.Count > 0;

    /// <summary>Checks whether the exception is requested but missing an allowlist.</summary>
    /// <param name="options">The issuer policy.</param>
    /// <returns>Whether a configuration warning is needed.</returns>
    public static bool IsUnscoped(ClientIdMetadataOptions options) => options.AllowLocalhostLoopback && !IsScoped(options);

    /// <summary>Checks whether the client may declare localhost.</summary>
    /// <param name="options">The issuer policy.</param>
    /// <param name="clientId">The exact metadata document client ID.</param>
    /// <returns>Whether the client may declare localhost.</returns>
    public static bool Admits(ClientIdMetadataOptions options, string clientId) =>
        options.AllowLocalhostLoopback && IsScoped(options) && options.LocalhostLoopbackClientIds.Contains(clientId, StringComparer.Ordinal);

    /// <summary>Checks whether a validated localhost callback may target the bound resource.</summary>
    /// <param name="options">The issuer policy.</param>
    /// <param name="clientId">The request's client ID.</param>
    /// <param name="redirectUri">The request's validated callback URI.</param>
    /// <param name="resource">The bound resource server, if any.</param>
    /// <returns>Whether the localhost exception requires refusing this grant.</returns>
    public static bool Refuses(ClientIdMetadataOptions options, string? clientId, string? redirectUri, ResourceServer? resource) =>
        clientId is not null && Admits(options, clientId) &&
        Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttp && uri.Host == "localhost" &&
        (resource is null || !options.LocalhostLoopbackResources.Select(ResourceIndicator.Normalize).OfType<string>().Intersect(resource.Indicators, StringComparer.Ordinal).Any());
}

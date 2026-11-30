// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OpenIddict.Abstractions;

namespace Cratis.Identity.Configuration;

/// <summary>
/// Represents a confidential client that may use the RFC 8693 token-exchange grant and nothing else.
/// </summary>
public class TokenExchangeClientOptions
{
    /// <summary>
    /// Gets or sets the client identifier. It must be unique across all clients.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the client secret, supplied through a secret store or environment. Outside Development it must have at least 32 characters.
    /// </summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the exact <see cref="ExternalIssuerOptions.Issuer"/> values whose subject tokens this client may present.
    /// </summary>
    public IList<string> Issuers { get; set; } = [];

    /// <summary>
    /// Gets or sets the audiences of the resource servers this client may request tokens for.
    /// </summary>
    public IList<string> Resources { get; set; } = [];

    /// <summary>
    /// Gets or sets the optional scope ceiling. When empty, any scope eligible for token exchange on an allowed resource is allowed.
    /// </summary>
    public IList<string> Scopes { get; set; } = [];

    /// <summary>
    /// Checks whether the client's exchange ceiling permits a scope other than <c language="text">offline_access</c>.
    /// </summary>
    /// <param name="scope">The requested scope.</param>
    /// <returns><see langword="true"/> if the client can request the scope for exchange.</returns>
    internal bool AllowsScope(string scope) =>
        !string.Equals(scope, OpenIddictConstants.Scopes.OfflineAccess, StringComparison.Ordinal) &&
        (Scopes.Count == 0 || Scopes.Contains(scope, StringComparer.Ordinal));
}

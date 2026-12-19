// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Configuration;

/// <summary>
/// Represents a first-party public client that pairs with a person through the RFC 8628 device flow and then holds a
/// refresh token for that one grant: a phone shortcut, a script or a small appliance with no browser of its own.
/// </summary>
/// <remarks>
/// Each pairing is its own authorization, so each device has its own credential identifier, appears in the person's
/// connected apps and is revoked on its own. The client can reach the device endpoint, the token endpoint and revocation
/// and nothing else, and only the scopes listed here.
/// </remarks>
public class DeviceClientOptions
{
    /// <summary>
    /// Gets or sets the client identifier. It must be unique across all clients.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name shown to the person when they approve a pairing. Defaults to the client identifier.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the scopes a pairing may carry. At least one is required, each owned by a configured resource server.
    /// </summary>
    public IList<string> Scopes { get; set; } = [];

    /// <summary>
    /// Gets or sets the absolute refresh-token lifetime from pairing. Defaults to the global refresh-token lifetime.
    /// </summary>
    public TimeSpan? RefreshTokenLifetime { get; set; }

    /// <summary>
    /// Gets the name shown to the person.
    /// </summary>
    internal string EffectiveDisplayName => string.IsNullOrWhiteSpace(DisplayName) ? ClientId : DisplayName;
}

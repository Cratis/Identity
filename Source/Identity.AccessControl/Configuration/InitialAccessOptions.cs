// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Configuration;

/// <summary>
/// Represents a place in a tenant that a product is given at deployment, before anybody has used an operator to decide it
/// (<c language="text">Identity:AccessControl:Products:&lt;name&gt;:InitialAccess</c>).
/// </summary>
public class InitialAccessOptions
{
    /// <summary>
    /// Gets or sets the tenant the member is given a place in.
    /// </summary>
    public string Tenant { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identity provider the member is known by, for example <c language="text">github</c>.
    /// </summary>
    public string IdentityProvider { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the subject of the member with that identity provider.
    /// </summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the role the member is given.
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Gets whether all of it is stated.
    /// </summary>
    /// <returns><see langword="true"/> when the tenant, identity provider, subject and role are all given.</returns>
    public bool IsComplete() =>
        !string.IsNullOrWhiteSpace(Tenant) &&
        !string.IsNullOrWhiteSpace(IdentityProvider) &&
        !string.IsNullOrWhiteSpace(Subject) &&
        !string.IsNullOrWhiteSpace(Role);
}

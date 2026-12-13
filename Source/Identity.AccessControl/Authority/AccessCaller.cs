// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Represents the caller the role authority answers for.
/// </summary>
/// <param name="Member">The person, by identity provider and subject; the represented person when someone acts on their behalf.</param>
/// <param name="Tenant">The tenant of the request; <see cref="TenantId.NotSet"/> when it names none.</param>
/// <param name="Client">The client id of a machine caller; <see cref="ClientId.NotSet"/> when the caller is a person.</param>
public record AccessCaller(Member Member, TenantId Tenant, ClientId Client)
{
    /// <summary>
    /// Gets whether the caller is a machine client.
    /// </summary>
    public bool IsMachine => !string.IsNullOrEmpty(Client.Value);
}

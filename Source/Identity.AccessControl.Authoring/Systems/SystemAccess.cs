// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Systems;

/// <summary>
/// The roles machine callers hold: every machine caller (empty client) or one named client.
/// </summary>
/// <param name="Client">The client; empty for every machine caller.</param>
/// <param name="Roles">The roles held.</param>
[ReadModel]
public record SystemAccess(ClientId Client, IEnumerable<RoleName> Roles)
{
    /// <summary>
    /// Gets the roles machine callers of a product hold, by client.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <returns>Every machine caller first, then the named clients in order.</returns>
    [Authorize(Policy = AccessControlPolicies.Operate)]
    public static async Task<IEnumerable<SystemAccess>> SystemsOf(AccessControlProductId product, IReadModels readModels)
    {
        var access = await ProductAccessReader.Read(readModels, product, ProductAccess.DefaultEnvironment);
        return
        [
            .. access.SystemRoles
                .GroupBy(held => held.Client.Value, StringComparer.Ordinal)
                .OrderBy(client => client.Key, StringComparer.Ordinal)
                .Select(client => new SystemAccess(new ClientId(client.Key), [.. client.Select(held => held.Role).OrderBy(role => role.Value, StringComparer.Ordinal)]))
        ];
    }
}

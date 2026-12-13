// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Groups;

/// <summary>
/// A group of a tenant: its name, members and roles.
/// </summary>
/// <param name="Group">The group.</param>
/// <param name="Name">The name of the group.</param>
/// <param name="Members">The members of the group.</param>
/// <param name="Roles">The roles the group holds.</param>
[ReadModel]
public record TenantGroup(GroupId Group, GroupName Name, IEnumerable<Member> Members, IEnumerable<RoleName> Roles)
{
    /// <summary>
    /// Gets the groups of a tenant of a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="caller">Who reads; only the operator reads another tenant than the one of the request.</param>
    /// <returns>The groups, ordered by name.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<TenantGroup>> GroupsOf(AccessControlProductId product, TenantId tenant, IReadModels readModels, IAccessControlCaller caller)
    {
        if (!AccessDecisions.MayRead(await caller.Current(), tenant))
        {
            return [];
        }

        var access = await ProductAccessReader.Read(readModels, product, ProductAccess.DefaultEnvironment);
        return
        [
            .. access.Groups
                .Where(group => group.Tenant == tenant)
                .OrderBy(group => group.Name.Value, StringComparer.Ordinal)
                .Select(group => new TenantGroup(
                    group.Group,
                    group.Name,
                    [.. access.GroupMembers.Where(held => held.Tenant == tenant && held.Group == group.Group).Select(held => held.Member)],
                    [.. access.RolesOf(tenant, group.Group).OrderBy(role => role.Value, StringComparer.Ordinal)]))
        ];
    }
}

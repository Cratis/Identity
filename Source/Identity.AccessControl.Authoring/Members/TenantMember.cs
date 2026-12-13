// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// A member of a tenant: the roles held directly, the groups the member is in and the roles that are effective.
/// </summary>
/// <param name="Member">The member.</param>
/// <param name="Roles">The roles the member holds directly.</param>
/// <param name="Groups">The groups the member is in.</param>
/// <param name="EffectiveRoles">The roles that are effective for the member: direct, through groups and carried, declared only.</param>
[ReadModel]
public record TenantMember(Member Member, IEnumerable<RoleName> Roles, IEnumerable<GroupId> Groups, IEnumerable<RoleName> EffectiveRoles)
{
    /// <summary>
    /// Gets the members of a tenant of a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="caller">Who reads; only the operator reads another tenant than the one of the request.</param>
    /// <param name="options">The authoring options: which environment's declaration gives the effective roles.</param>
    /// <returns>The members, ordered by identity provider and subject.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<TenantMember>> MembersOf(AccessControlProductId product, TenantId tenant, IReadModels readModels, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options) =>
        AccessDecisions.MayRead(await caller.Current(), tenant) ? TenantMembers.Of(await ProductAccessReader.Read(readModels, product, options.Value.EnvironmentOf(product)), tenant) : [];
}

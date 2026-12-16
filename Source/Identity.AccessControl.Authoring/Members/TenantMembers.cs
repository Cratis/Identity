// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Lists the members of a tenant from what is held for a product.
/// </summary>
public static class TenantMembers
{
    /// <summary>
    /// Gets the members of a tenant from what is held for the product.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="profiles">How members are shown, where recorded.</param>
    /// <returns>The members, ordered by identity provider and subject.</returns>
    public static IEnumerable<TenantMember> Of(ProductAccess access, TenantId tenant, IReadOnlyDictionary<Member, MemberProfile>? profiles = null) =>
    [
        .. access.MembersOf(tenant)
            .OrderBy(member => member.IdentityProvider, StringComparer.Ordinal)
            .ThenBy(member => member.Subject, StringComparer.Ordinal)
            .Select(member => new TenantMember(
                member,
                [.. access.MemberRoles.Where(held => held.Tenant == tenant && held.Member == member).Select(held => held.Role).OrderBy(role => role.Value, StringComparer.Ordinal)],
                [.. access.GroupsOf(tenant, member)],
                access.EffectiveFor(tenant, member),
                profiles?.GetValueOrDefault(member)?.Name.Value ?? string.Empty,
                profiles?.GetValueOrDefault(member)?.Email.Value ?? string.Empty))
    ];
}

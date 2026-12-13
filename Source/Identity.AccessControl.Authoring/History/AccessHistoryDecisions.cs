// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.History;

/// <summary>
/// Maps decisions to the entries of the access history.
/// </summary>
public static class AccessHistoryDecisions
{
    /// <summary>
    /// Gets the history entry of a decision, with the tenant it is about.
    /// </summary>
    /// <param name="decision">The decision.</param>
    /// <returns>The tenant and entry, or <see langword="null"/> when it is not a decision about a tenant.</returns>
    public static (TenantId Tenant, AccessHistoryEntry Entry)? EntryFor(object decision) => decision switch
    {
        RoleAssignedToMember e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(RoleAssignedToMember), e.Member, null, null, e.Role)),
        RoleWithdrawnFromMember e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(RoleWithdrawnFromMember), e.Member, null, null, e.Role)),
        GroupDefined e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(GroupDefined), null, e.Group, e.Name, null)),
        GroupRenamed e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(GroupRenamed), null, e.Group, e.Name, null)),
        GroupRemoved e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(GroupRemoved), null, e.Group, null, null)),
        MemberAddedToGroup e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(MemberAddedToGroup), e.Member, e.Group, null, null)),
        MemberRemovedFromGroup e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(MemberRemovedFromGroup), e.Member, e.Group, null, null)),
        RoleAssignedToGroup e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(RoleAssignedToGroup), null, e.Group, null, e.Role)),
        RoleWithdrawnFromGroup e => (e.Tenant, new(e.DecidedAt, e.DecidedBy, nameof(RoleWithdrawnFromGroup), null, e.Group, null, e.Role)),
        _ => null
    };
}

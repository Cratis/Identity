// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Receiving;

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// What the operator decided about access in one tenant of a product, as the product received it: kept in the product's
/// event store, in the tenant's namespace, under the product.
/// </summary>
/// <remarks>
/// <para>
/// It is folded from the decisions recorded in the tenant's namespace. It keeps the newest decision per holding: per member and role, per group, per group
/// and member, and per group and role. Decisions are compared by when the operator took them; when two carry the same time,
/// the one recorded last wins. So a decision that arrives late does not undo a newer one, and a withdrawal is a decision
/// like an assignment.
/// </para>
/// <para>
/// A role that is not declared is kept like any other. It is never effective; declaring it later makes it effective without
/// a replay.
/// </para>
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="MemberRoles">The newest decision per member and role.</param>
/// <param name="Groups">The newest decisions per group.</param>
/// <param name="GroupMembers">The newest decision per group and member.</param>
/// <param name="GroupRoles">The newest decision per group and role.</param>
public record TenantAccess(
    string Product,
    IEnumerable<MemberRoleDecision> MemberRoles,
    IEnumerable<GroupDecision> Groups,
    IEnumerable<GroupMemberDecision> GroupMembers,
    IEnumerable<GroupRoleDecision> GroupRoles)
{
    /// <summary>
    /// Gets the roles a member holds, directly and through the groups that exist and that they are in.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The roles held, before expansion.</returns>
    public IEnumerable<RoleName> HeldBy(Member member)
    {
        var groups = GroupMembers
            .Where(held => held.Member == member && held.Decision.Holds && Exists(held.Group))
            .Select(held => held.Group)
            .ToHashSet();
        return MemberRoles.Where(held => held.Member == member && held.Decision.Holds).Select(held => held.Role)
            .Concat(GroupRoles.Where(held => groups.Contains(held.Group) && held.Decision.Holds).Select(held => held.Role))
            .Distinct();
    }

    /// <summary>
    /// Gets whether the operator gave a member a place in the tenant: a role held directly, or a membership of a group that
    /// exists. A role that is not declared still counts: the place is the operator's decision, not the product's.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> when the member has a place in the tenant; otherwise <see langword="false"/>.</returns>
    public bool Includes(Member member) =>
        MemberRoles.Any(held => held.Member == member && held.Decision.Holds) ||
        GroupMembers.Any(held => held.Member == member && held.Decision.Holds && Exists(held.Group));

    /// <summary>
    /// Gets whether a group exists.
    /// </summary>
    /// <param name="group">The group.</param>
    /// <returns><see langword="true"/> when it does; otherwise <see langword="false"/>.</returns>
    public bool Exists(GroupId group) => Groups.Any(held => held.Group == group && held.Existence.Holds);

    /// <summary>
    /// Gets what is held in a tenant of a product before any decision.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The empty <see cref="TenantAccess"/>.</returns>
    public static TenantAccess Empty(string product) => new(product, [], [], [], []);

    /// <summary>
    /// Folds the decisions about a tenant, in the order they were recorded.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="decisions">The decisions, in the order they were recorded.</param>
    /// <returns>What is held.</returns>
    public static TenantAccess Of(string product, IEnumerable<object> decisions) =>
        decisions.Aggregate(Empty(product), (state, decision) => state.Apply(decision));

    /// <summary>
    /// Applies one decision, unless a newer decision about the same holding is recorded. Anything that is not a decision about
    /// a tenant changes nothing.
    /// </summary>
    /// <param name="decision">The decision, public or as recorded.</param>
    /// <returns>The next state.</returns>
    public TenantAccess Apply(object decision) => (ReceivedDecisions.PublicOf(decision) ?? decision) switch
    {
        RoleAssignedToMember e => Member(e.Member, e.Role, new(true, e.DecidedAt)),
        RoleWithdrawnFromMember e => Member(e.Member, e.Role, new(false, e.DecidedAt)),
        GroupDefined e => Group(e.Group, e.Name, e.DecidedAt, new(true, e.DecidedAt)),
        GroupRenamed e => Group(e.Group, e.Name, e.DecidedAt, null),
        GroupRemoved e => Group(e.Group, null, e.DecidedAt, new(false, e.DecidedAt)),
        MemberAddedToGroup e => GroupMember(e.Group, e.Member, new(true, e.DecidedAt)),
        MemberRemovedFromGroup e => GroupMember(e.Group, e.Member, new(false, e.DecidedAt)),
        RoleAssignedToGroup e => GroupRole(e.Group, e.Role, new(true, e.DecidedAt)),
        RoleWithdrawnFromGroup e => GroupRole(e.Group, e.Role, new(false, e.DecidedAt)),
        _ => this
    };

    TenantAccess Member(Member member, RoleName role, Decision decision)
    {
        var existing = MemberRoles.FirstOrDefault(held => held.Member == member && held.Role == role);
        if (existing?.Decision.IsReplacedBy(decision.DecidedAt) == false) return this;
        return this with { MemberRoles = [.. MemberRoles.Where(held => held != existing), new MemberRoleDecision(member, role, decision)] };
    }

    TenantAccess Group(GroupId group, GroupName? name, DateTimeOffset decidedAt, Decision? existence)
    {
        var existing = Groups.FirstOrDefault(held => held.Group == group) ?? new GroupDecision(group, GroupName.NotSet, DateTimeOffset.MinValue, new(false, DateTimeOffset.MinValue));
        var next = existing;
        if (name is not null && decidedAt >= existing.NamedAt)
        {
            next = next with { Name = name, NamedAt = decidedAt };
        }

        if (existence is not null && existing.Existence.IsReplacedBy(existence.DecidedAt))
        {
            next = next with { Existence = existence };
        }

        return this with { Groups = [.. Groups.Where(held => held.Group != group), next] };
    }

    TenantAccess GroupMember(GroupId group, Member member, Decision decision)
    {
        var existing = GroupMembers.FirstOrDefault(held => held.Group == group && held.Member == member);
        if (existing?.Decision.IsReplacedBy(decision.DecidedAt) == false) return this;
        return this with { GroupMembers = [.. GroupMembers.Where(held => held != existing), new GroupMemberDecision(group, member, decision)] };
    }

    TenantAccess GroupRole(GroupId group, RoleName role, Decision decision)
    {
        var existing = GroupRoles.FirstOrDefault(held => held.Group == group && held.Role == role);
        if (existing?.Decision.IsReplacedBy(decision.DecidedAt) == false) return this;
        return this with { GroupRoles = [.. GroupRoles.Where(held => held != existing), new GroupRoleDecision(group, role, decision)] };
    }
}

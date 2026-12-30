// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// The rules of every access control decision, taken against what is held for the product.
/// </summary>
/// <remarks>
/// <para>
/// A decision records exactly one fact (the public decision, carried by the event the operator records it as; see
/// <see cref="DecisionEvents"/>), nothing when it would change nothing (assigning what is held, withdrawing what is
/// not), or is refused with a validation result. The rules:
/// </para>
/// <list type="bullet">
/// <item><description>Only the operator manages access in a tenant other than the one of the request, or without one.</description></item>
/// <item><description>A role must be declared by the product, or be one of Cratis Identity's own, once the product has declared.</description></item>
/// <item><description>A role the product marks operator only is assigned by the operator only.</description></item>
/// <item><description>Nobody gives themselves a role they do not already hold, unless they are the operator.</description></item>
/// <item><description>No decision leaves a tenant that has an access administrator without one.</description></item>
/// </list>
/// </remarks>
public static class AccessDecisions
{
    static AccessDecision Nothing => AccessDecision.Success([]);

    static AccessDecision NoSuchGroup => Refused("The tenant has no such group.");

    /// <summary>
    /// Decides assigning a role to a member.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <param name="role">The role.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision AssignRoleToMember(ProductAccess access, Caller caller, TenantId tenant, Member member, RoleName role)
    {
        if (RefusedFor(access, caller, tenant, role) is { } refused) return refused;
        if (access.MemberRoles.Contains(new MemberRole(tenant, member, role))) return Nothing;
        if (!caller.IsOperator && caller.Member == member && !access.EffectiveFor(tenant, member).Contains(role))
        {
            return Refused("You can not give yourself a role you do not already hold.");
        }

        return Record(new RoleAssignedToMember(tenant, member, role, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides recording that a member belongs to a tenant.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision RecordMemberJoined(ProductAccess access, Caller caller, TenantId tenant, Member member)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (access.IsListed(tenant, member)) return Nothing;
        return AccessDecision.Success([new MemberJoinedTenantRecorded(tenant, member)]);
    }

    /// <summary>
    /// Decides removing a member from a tenant: every role and group membership is withdrawn and the member is delisted.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision RemoveMemberFromTenant(ProductAccess access, Caller caller, TenantId tenant, Member member)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (!access.IsListed(tenant, member)) return Nothing;

        List<object> decisions = [];
        decisions.AddRange(access.MemberRoles
            .Where(held => held.Tenant == tenant && held.Member == member)
            .Select(held => DecisionEvents.Record(new RoleWithdrawnFromMember(tenant, member, held.Role, caller.Now, caller.Decider))));
        decisions.AddRange(access.GroupMembers
            .Where(held => held.Tenant == tenant && held.Member == member)
            .Select(held => DecisionEvents.Record(new MemberRemovedFromGroup(tenant, held.Group, member, caller.Now, caller.Decider))));
        decisions.Add(new MemberRemovedFromTenantRecorded(tenant, member));

        var after = access with
        {
            MemberRoles = [.. access.MemberRoles.Where(held => held.Tenant != tenant || held.Member != member)],
            GroupMembers = [.. access.GroupMembers.Where(held => held.Tenant != tenant || held.Member != member)],
            Members = [.. (access.Members ?? []).Where(held => held.Tenant != tenant || held.Member != member)]
        };
        return access.AdministratorsIn(tenant) > 0 && after.AdministratorsIn(tenant) == 0
            ? Refused("This would leave the tenant without an access administrator.")
            : AccessDecision.Success(decisions);
    }

    /// <summary>
    /// Decides recording how a member is shown.
    /// </summary>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant the member belongs to.</param>
    /// <param name="current">The profile held now.</param>
    /// <param name="recorded">The profile to record.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision RecordMemberProfile(Caller caller, TenantId tenant, MemberProfile? current, MemberProfileRecorded recorded)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (current is not null && current.Name == recorded.Name && current.Email == recorded.Email) return Nothing;
        return AccessDecision.Success([recorded]);
    }

    /// <summary>
    /// Decides withdrawing a role from a member.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <param name="role">The role.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision WithdrawRoleFromMember(ProductAccess access, Caller caller, TenantId tenant, Member member, RoleName role)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (!access.MemberRoles.Contains(new MemberRole(tenant, member, role))) return Nothing;
        return Keeping(access, tenant, new RoleWithdrawnFromMember(tenant, member, role, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides defining a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <param name="name">The name of the group.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision DefineGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group, GroupName name)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        var existing = access.GroupOf(tenant, group);
        if (existing is not null)
        {
            return existing.Name == name ? Nothing : Refused("The group already exists. Rename it instead.");
        }

        return Record(new GroupDefined(tenant, group, name, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides renaming a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <param name="name">The new name of the group.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision RenameGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group, GroupName name)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        var existing = access.GroupOf(tenant, group);
        if (existing is null) return NoSuchGroup;
        return existing.Name == name ? Nothing : Record(new GroupRenamed(tenant, group, name, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides removing a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision RemoveGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (!access.HasGroup(tenant, group)) return Nothing;
        return Keeping(access, tenant, new GroupRemoved(tenant, group, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides adding a member to a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <param name="member">The member.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision AddMemberToGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group, Member member)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (!access.HasGroup(tenant, group)) return NoSuchGroup;
        if (access.GroupMembers.Contains(new GroupMember(tenant, group, member))) return Nothing;
        var roles = access.RolesOf(tenant, group).ToArray();
        if (!caller.IsOperator && roles.Any(role => access.DeclarationOf(role)?.OperatorOnly == true))
        {
            return Refused("The group holds a role only the operator assigns.");
        }

        if (!caller.IsOperator && caller.Member == member && !HoldsAll(access, tenant, member, roles))
        {
            return Refused("You can not add yourself to a group that holds a role you do not already hold.");
        }

        return Record(new MemberAddedToGroup(tenant, group, member, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides removing a member from a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <param name="member">The member.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision RemoveMemberFromGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group, Member member)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (!access.GroupMembers.Contains(new GroupMember(tenant, group, member))) return Nothing;
        return Keeping(access, tenant, new MemberRemovedFromGroup(tenant, group, member, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides assigning a role to a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <param name="role">The role.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision AssignRoleToGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group, RoleName role)
    {
        if (RefusedFor(access, caller, tenant, role) is { } refused) return refused;
        if (!access.HasGroup(tenant, group)) return NoSuchGroup;
        if (access.GroupRoles.Contains(new GroupRole(tenant, group, role))) return Nothing;
        if (!caller.IsOperator && caller.Member is { } self && access.GroupsOf(tenant, self).Contains(group) && !access.EffectiveFor(tenant, self).Contains(role))
        {
            return Refused("You can not give a group you are in a role you do not already hold.");
        }

        return Record(new RoleAssignedToGroup(tenant, group, role, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides withdrawing a role from a group.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <param name="role">The role.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision WithdrawRoleFromGroup(ProductAccess access, Caller caller, TenantId tenant, GroupId group, RoleName role)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (!access.GroupRoles.Contains(new GroupRole(tenant, group, role))) return Nothing;
        return Keeping(access, tenant, new RoleWithdrawnFromGroup(tenant, group, role, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides assigning a role to machine callers: every machine caller, or one client.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="client">The client; <see cref="ClientId.NotSet"/> for every machine caller.</param>
    /// <param name="role">The role.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision AssignRoleToSystem(ProductAccess access, Caller caller, ClientId client, RoleName role)
    {
        if (RefusedForRole(access, role) is { } refused) return refused;
        if (access.DeclarationOf(role)?.SystemOwner == true)
        {
            return Refused($"The role '{role.Value}' is for the system owner and is assigned only to people in the system owner tenant.");
        }

        client = ProductAccess.ClientOf(client);
        if (access.SystemRoles.Contains(new SystemRole(client, role))) return Nothing;
        return Record(new RoleAssignedToSystem(client, role, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides withdrawing a role from machine callers: every machine caller, or one client.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="client">The client; <see cref="ClientId.NotSet"/> for every machine caller.</param>
    /// <param name="role">The role.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision WithdrawRoleFromSystem(ProductAccess access, Caller caller, ClientId client, RoleName role)
    {
        client = ProductAccess.ClientOf(client);
        if (!access.SystemRoles.Contains(new SystemRole(client, role))) return Nothing;
        return Record(new RoleWithdrawnFromSystem(client, role, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Decides which tenant owns the product, and whether the people of that tenant may enter every tenant. Only the operator decides it.
    /// Deciding what is decided records nothing.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="owner">The owner tenant; empty for none.</param>
    /// <param name="mayEnterAnyTenant">Whether the people who hold a system owner role in the owner tenant may enter every tenant.</param>
    /// <returns>The decision.</returns>
    public static AccessDecision SetProductOwner(ProductAccess access, Caller caller, TenantId owner, bool mayEnterAnyTenant)
    {
        owner = string.IsNullOrWhiteSpace(owner?.Value) ? TenantId.NotSet : owner;
        if (!caller.IsOperator) return Refused("Only the operator decides which tenant owns the product.");
        if (owner == TenantId.NotSet && mayEnterAnyTenant) return Refused("Name the owner tenant whose people may enter every tenant.");
        var decided = new ProductOwnership(owner, mayEnterAnyTenant);
        if (access.Ownership == decided) return Nothing;
        return Record(new ProductOwnerSet(owner, mayEnterAnyTenant, caller.Now, caller.Decider));
    }

    /// <summary>
    /// Gets whether a caller may read access in a tenant: the operator always, anyone else only in the tenant of the request.
    /// </summary>
    /// <param name="caller">Who reads.</param>
    /// <param name="tenant">The tenant.</param>
    /// <returns><see langword="true"/> when they may; otherwise <see langword="false"/>.</returns>
    public static bool MayRead(Caller caller, TenantId tenant) => caller.IsOperator || caller.RequestTenant == tenant;

    static AccessDecision Record(object decision) => AccessDecision.Success([DecisionEvents.Record(decision)]);

    static AccessDecision Refused(string message) => AccessDecision.Failed(ValidationResult.Error(message));

    static AccessDecision? RefusedForTenant(Caller caller, TenantId tenant) =>
        !caller.IsOperator && caller.RequestTenant != tenant
            ? Refused("Access can only be managed in the tenant you are signed in to.")
            : null;

    static AccessDecision? RefusedForRole(ProductAccess access, RoleName role) =>
        access.HasDeclared && !EffectiveRoles.IsKnown(role, access.DeclaredRoles)
            ? Refused($"The product does not declare the role '{role.Value}'.")
            : null;

    static AccessDecision? RefusedFor(ProductAccess access, Caller caller, TenantId tenant, RoleName role)
    {
        if (RefusedForTenant(caller, tenant) is { } refused) return refused;
        if (RefusedForRole(access, role) is { } undeclared) return undeclared;
        if (access.DeclarationOf(role)?.SystemOwner == true && (access.OwnerTenant is not { } owner || owner != tenant))
        {
            return Refused($"The role '{role.Value}' is for the system owner and is assigned only in the system owner tenant.");
        }

        return !caller.IsOperator && access.DeclarationOf(role)?.OperatorOnly == true
            ? Refused($"Only the operator assigns the role '{role.Value}'.")
            : null;
    }

    static bool HoldsAll(ProductAccess access, TenantId tenant, Member member, IEnumerable<RoleName> roles)
    {
        var effective = access.EffectiveFor(tenant, member);
        return EffectiveRoles.Of(roles, access.DeclaredRoles).All(effective.Contains);
    }

    static AccessDecision Keeping(ProductAccess access, TenantId tenant, object decision) =>
        access.AdministratorsIn(tenant) > 0 && access.Apply(decision).AdministratorsIn(tenant) == 0
            ? Refused("This would leave the tenant without an access administrator.")
            : Record(decision);
}

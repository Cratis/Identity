// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Groups;

/// <summary>
/// Gives a group of a tenant a role, which every member of the group then holds. Giving a role the group holds records nothing.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Role">The role.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record AssignRoleToGroup(AccessControlProductId Product, TenantId Tenant, GroupId Group, RoleName Role) : ITenantDecisionCommand
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value.ToString());

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="access">What is held for the product, read fresh from the event log.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="options">The authoring options: which environment's declaration counts.</param>
    /// <returns>The decision.</returns>
    public async Task<AccessDecision> Handle(ProductAccess? access, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options) =>
        AccessDecisions.AssignRoleToGroup(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), Tenant, Group, Role);
}

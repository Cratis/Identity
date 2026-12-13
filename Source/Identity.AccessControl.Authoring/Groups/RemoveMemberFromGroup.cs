// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Groups;

/// <summary>
/// Removes a member from a group of a tenant. Removing a member who is not in the group records nothing; removing the last
/// access administrator of the tenant is refused.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Member">The member, by identity provider and subject.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record RemoveMemberFromGroup(AccessControlProductId Product, TenantId Tenant, GroupId Group, Member Member) : ITenantDecisionCommand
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
        AccessDecisions.RemoveMemberFromGroup(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), Tenant, Group, Member);
}

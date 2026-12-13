// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Groups;

/// <summary>
/// Renames a group of a tenant. Renaming it to the name it has records nothing.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Name">The new name of the group.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record RenameGroup(AccessControlProductId Product, TenantId Tenant, GroupId Group, GroupName Name) : ITenantDecisionCommand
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
        AccessDecisions.RenameGroup(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), Tenant, Group, Name);
}

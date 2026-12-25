// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Removes a member from a tenant: every role and group membership they hold is withdrawn, and they are no longer listed.
/// Removing a person who is not a member records nothing; removing the last access administrator of the tenant is refused.
/// Removal is an access decision only. A product that also releases the person's seat does so from the roles being withdrawn.
/// The person can be invited again later, and the history of what was decided is kept.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member, by identity provider and subject.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record RemoveMemberFromTenant(AccessControlProductId Product, TenantId Tenant, Member Member) : ITenantDecisionCommand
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
        AccessDecisions.RemoveMemberFromTenant(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), Tenant, Member);
}

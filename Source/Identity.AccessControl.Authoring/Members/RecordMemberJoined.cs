// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Records that a member belongs to a tenant, so they are listed and can be given roles. Recording a member that is listed
/// records nothing.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member, by identity provider and subject.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record RecordMemberJoined(AccessControlProductId Product, TenantId Tenant, Member Member) : ITenantDecisionCommand
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value.ToString());

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="access">What is held for the product, read fresh from the event log.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="options">The authoring options.</param>
    /// <returns>The decision.</returns>
    public async Task<AccessDecision> Handle(ProductAccess? access, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options) =>
        AccessDecisions.RecordMemberJoined(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), Tenant, Member);
}

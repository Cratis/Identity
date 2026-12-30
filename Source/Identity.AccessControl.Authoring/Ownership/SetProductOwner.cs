// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Ownership;

/// <summary>
/// Decides which tenant owns the product, and whether the people who hold a system owner role in it may enter every tenant. Only the
/// operator decides it, and it replaces what the product's host is configured with. Deciding what is decided records nothing.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="OwnerTenant">The tenant of the organization that owns the product; empty for none.</param>
/// <param name="OwnerMembersMayEnterAnyTenant">Whether the people who hold a system owner role in the owner tenant may enter every tenant.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Operate)]
public record SetProductOwner(AccessControlProductId Product, TenantId OwnerTenant, bool OwnerMembersMayEnterAnyTenant) : IAccessDecisionCommand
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
        AccessDecisions.SetProductOwner(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), OwnerTenant, OwnerMembersMayEnterAnyTenant);
}
